namespace Ppid.Captura.Maui;

/// <summary>
/// WebView da tela de captura. Tipo próprio para que o mapper do SDK configure só este WebView, e para levar à
/// camada de plataforma a origem da captura (permissões só para ela) e o aviso de renderizador perdido.
/// </summary>
internal sealed class CapturaWebView : WebView
{
    public CapturaWebView(Uri captura) => Captura = captura;

    /// <summary>Endereço validado da captura; define a origem aceita (esquema, host e porta).</summary>
    public Uri Captura { get; }

    /// <summary>Chamado pela plataforma quando o processo de renderização morre e o WebView precisa ser recriado.</summary>
    public Action? AoPerderRenderizador { get; set; }
}

/// <summary>
/// Tela modal da captura: um WebView em tela cheia com a página da PPID. Cada navegação passa por
/// <see cref="Navegacao.Classificar"/>: a página avisa o app navegando para <c>/onboarding/eventos/…</c> (interceptado e
/// cancelado), endereços https de fora abrem no navegador do aparelho (sem o fragmento) e o resto é bloqueado.
/// Depois de <c>concluida</c> ou <c>encerrada</c> a tela fecha sozinha em <see cref="OpcoesCaptura.AtrasoFechamentoFinal"/>,
/// salvo <see cref="OpcoesCaptura.FecharNoFim"/> desligado; <c>erro</c> não fecha.
/// A URL montada (com o token no fragmento) fica só no campo <see cref="_url"/>, em memória, enquanto a tela existe:
/// nada em disco, estado salvo ou log. Se o WebView for recriado, a mesma URL é recarregada.
/// </summary>
internal sealed partial class CapturaPage : ContentPage
{
    private readonly Uri _captura;
    private readonly Uri _url;
    private readonly OpcoesCaptura _opcoes;
    private readonly Application? _app;
    private readonly TaskCompletionSource<ResultadoCaptura> _resultado =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private CapturaWebView _web;
    private readonly AcumuladorDeResultado _acumulador = new();
    private bool _fechamentoAgendado;
    private bool _fechando;
    private bool _encerrada;
    private bool _completada;
    private Window? _janela;

    public CapturaPage(Uri captura, Uri url, OpcoesCaptura opcoes)
    {
        _captura = captura;
        _url = url;
        _opcoes = opcoes;
        _app = Application.Current;

        NavigationPage.SetHasNavigationBar(this, false);
#if NET10_0_OR_GREATER
        // Borda a borda: a página da PPID resolve a área segura com env(safe-area-inset-*).
        SafeAreaEdges = SafeAreaEdges.None;
#endif
        _web = NovaWebView();
        Content = _web;

        if (_app is not null) _app.ModalPopped += AoDesempilhar;
        Unloaded += AoDescarregar;
    }

    /// <summary>Chamado uma vez quando o resultado é entregue (libera a vaga de captura aberta).</summary>
    public Action? AoCompletar { get; set; }

    /// <summary>Completa quando a tela sai da pilha modal, por ela mesma ou pelo app.</summary>
    public Task<ResultadoCaptura> Resultado => _resultado.Task;

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (_encerrada) return;
        EntrarBordaABorda();
        if (_janela is null && Window is { } janela)
        {
            _janela = janela;
            janela.Destroying += AoDestruirJanela;
        }
    }

    /// <summary>Voltar do sistema fecha a captura, como fechar a aba na página hospedada.</summary>
    protected override bool OnBackButtonPressed()
    {
        _ = FecharAsync();
        return true;
    }

    private CapturaWebView NovaWebView()
    {
        var web = new CapturaWebView(_captura)
        {
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill,
            Source = new UrlWebViewSource { Url = _url.AbsoluteUri },
        };
        web.Navigating += AoNavegar;
        web.HandlerChanging += AoTrocarHandler;
        web.AoPerderRenderizador = () => MainThread.BeginInvokeOnMainThread(RecriarWebView);
        return web;
    }

    /// <summary>O processo de renderização morreu: descarta o WebView e carrega a mesma URL num novo.</summary>
    private void RecriarWebView()
    {
        if (_encerrada) return;
        var antigo = _web;
        antigo.Navigating -= AoNavegar;
        antigo.AoPerderRenderizador = null;
        _web = NovaWebView();
        Content = _web;
        Desligar(antigo);
    }

    private void AoNavegar(object? sender, WebNavigatingEventArgs e)
    {
        if (_encerrada || !Uri.TryCreate(e.Url, UriKind.Absolute, out var alvo))
        {
            e.Cancel = true;
            return;
        }

        switch (Navegacao.Classificar(_captura, alvo))
        {
            case Destino.Carregar:
                return;

            case Destino.Evento:
                e.Cancel = true;
                // Fora do Navigating: o MAUI ainda usa o PlatformView depois deste callback, e fechar (ou um
                // PopModalAsync do app no AoEvento) desconecta o handler — PlatformView nulo derruba o app.
                if (Navegacao.LerEvento(alvo) is { } evento)
                    Dispatcher.Dispatch(() =>
                    {
                        if (!_encerrada) TratarEvento(evento);
                    });
                return;

            case Destino.Externo:
                e.Cancel = true;
                _ = AbrirNoNavegadorAsync(alvo);
                return;

            default:
                e.Cancel = true;
                return;
        }
    }

    private void TratarEvento(EventoCaptura evento)
    {
        // Vale o último final visto, mas concluida é definitiva (ver AcumuladorDeResultado). concluida e encerrada
        // travam a página e pedem o fechamento; erro não trava (a página pode tentar de novo e concluir).
        var final = _acumulador.Registrar(evento);

        try
        {
            _opcoes.AoEvento?.Invoke(evento);
        }
        catch (Exception ex)
        {
            // Falha no callback do app não pode quebrar a captura nem impedir o fechamento.
#if DEBUG
            System.Diagnostics.Debug.WriteLine($"PpidCaptura: AoEvento lançou {ex.GetType().Name}");
#else
            _ = ex;
#endif
        }

        if (evento.Tipo == TipoEvento.Fechar) _ = FecharAsync();
        else if (final && _opcoes.FecharNoFim && !_fechamentoAgendado)
        {
            // Uma vez só: com o WebView recriado, a página pode repetir o evento final.
            _fechamentoAgendado = true;
            _ = FecharNoFimAsync();
        }
    }

    /// <summary>
    /// Fecha a tela depois do atraso, para a pessoa ver a mensagem final da página. Se nesse meio tempo ela saiu (o app
    /// chamou <c>PopModalAsync</c> no <c>AoEvento</c>, voltar do sistema, botão da página), não faz nada; se outro
    /// modal estiver por cima, o <see cref="FecharAsync"/> também não tira nada.
    /// </summary>
    private async Task FecharNoFimAsync()
    {
        try
        {
            await Task.Delay(OpcoesCaptura.AtrasoFechamentoFinal);
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                if (_encerrada || _completada) return;
                await FecharAsync();
            });
        }
        catch (Exception)
        {
            // Fechamento automático é conveniência: falhar aqui deixa a tela aberta para a pessoa fechar.
        }
    }

    private static async Task AbrirNoNavegadorAsync(Uri alvo)
    {
        if (alvo.Scheme != Uri.UriSchemeHttps) return;
        try
        {
            // O fragmento é da página e nunca vai ao navegador do sistema.
            await Launcher.Default.OpenAsync(Navegacao.SemFragmento(alvo));
        }
        catch (Exception)
        {
            // Sem navegador disponível: a navegação já foi cancelada; nada a fazer.
        }
    }

    /// <summary>
    /// Fecha a tela, e só se ela for a do topo (não tira um modal do app por engano). Uma tentativa por vez; se o pop
    /// falhar, o resultado é entregue mesmo assim e uma nova tentativa (voltar, fechar) pode tirar a tela.
    /// </summary>
    private async Task FecharAsync()
    {
        if (_fechando) return;
        _fechando = true;
        try
        {
            if (Navigation.ModalStack.LastOrDefault() != this) return;
            // Libera a câmera antes da animação de saída.
            Encerrar();
            await Navigation.PopModalAsync(animated: true);
        }
        catch (Exception)
        {
            // Pop falhou: a tela pode continuar na pilha; a próxima tentativa refaz o pop.
        }
        finally
        {
            _fechando = false;
            // O ModalPopped normalmente já completou; isto cobre pop com falha e app sem Application.Current.
            if (_encerrada) Completar();
        }
    }

    private void AoDesempilhar(object? sender, ModalPoppedEventArgs e)
    {
        if (!ReferenceEquals(e.Modal, this)) return;
        EncerrarECompletar();
    }

    /// <summary>Saiu da árvore visual sem ModalPopped (janela ou atividade destruída): encerra como fechada.</summary>
    private void AoDescarregar(object? sender, EventArgs e)
    {
        if (_completada || Navigation.ModalStack.Contains(this)) return;
        EncerrarECompletar();
    }

    /// <summary>
    /// Janela destruída (inclusive atividade recriada por mudança de configuração não declarada em
    /// <c>ConfigurationChanges</c>): a captura fecha como <see cref="TipoResultado.Fechada"/>.
    /// </summary>
    private void AoDestruirJanela(object? sender, EventArgs e) => EncerrarECompletar();

    /// <summary>Falha ao liberar a plataforma (janela já destruída, por exemplo) não impede a entrega do resultado.</summary>
    private void EncerrarECompletar()
    {
        try
        {
            Encerrar();
        }
        finally
        {
            Completar();
        }
    }

    /// <summary>Entrega o resultado exatamente uma vez e libera a vaga de captura aberta.</summary>
    private void Completar()
    {
        if (_completada) return;
        _completada = true;
        if (_app is not null) _app.ModalPopped -= AoDesempilhar;
        Unloaded -= AoDescarregar;
        if (_janela is not null) _janela.Destroying -= AoDestruirJanela;
        _janela = null;
        AoCompletar?.Invoke();
        _resultado.TrySetResult(_acumulador.Resultado);
    }

    /// <summary>
    /// Desfaz o que o <see cref="PpidCaptura.AbrirAsync"/> preparou quando o push falha: a tela nunca abriu, então não
    /// há resultado a entregar (o chamador recebe a exceção).
    /// </summary>
    public void Descartar()
    {
        _completada = true;
        if (_app is not null) _app.ModalPopped -= AoDesempilhar;
        Unloaded -= AoDescarregar;
        Encerrar();
    }

    /// <summary>
    /// Idempotente: restaura as barras do sistema e desliga o WebView (a plataforma o destrói). Antes de
    /// desligar, tira a URL do WebView e o WebView da tela, para que uma nova renderização durante a animação de
    /// saída não recarregue a captura sem a interceptação.
    /// </summary>
    private void Encerrar()
    {
        if (_encerrada) return;
        _encerrada = true;
        var web = _web;
        web.Navigating -= AoNavegar;
        web.AoPerderRenderizador = null;
        SairBordaABorda();
        web.Source = new UrlWebViewSource { Url = "about:blank" };
        Content = null;
        Desligar(web);
    }

    /// <summary>
    /// Desliga o handler e destrói o WebView nativo, o que encerra a câmera da página. O nativo é pego antes: o
    /// <c>DisconnectHandler</c> do MAUI zera o <c>PlatformView</c>, e o <c>HandlerChanging</c> não chega com ele.
    /// </summary>
    private void Desligar(CapturaWebView web)
    {
        if (web.Handler is not { } handler) return;
        var nativo = handler.PlatformView;
        handler.DisconnectHandler();
        if (nativo is not null) LiberarPlataforma(nativo);
    }

    private void AoTrocarHandler(object? sender, HandlerChangingEventArgs e)
    {
        // Troca de handler feita pelo próprio MAUI (aqui o nativo ainda está presente).
        if (e.OldHandler?.PlatformView is { } nativo) LiberarPlataforma(nativo);
    }

    /// <summary>Põe a janela borda a borda enquanto a captura está aberta (por plataforma).</summary>
    partial void EntrarBordaABorda();

    /// <summary>Desfaz <see cref="EntrarBordaABorda"/> (por plataforma).</summary>
    partial void SairBordaABorda();

    /// <summary>Destrói o WebView nativo que está sendo desligado (por plataforma).</summary>
    partial void LiberarPlataforma(object nativo);
}
