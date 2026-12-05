using Ppid.Captura.Maui;

namespace Exemplo.Maui;

/// <summary>
/// Tela única do exemplo. A captureUrl chega por intent extra (ver MainActivity) e nunca é exibida: só o
/// resultado e os eventos, que não carregam o token.
/// </summary>
public class PaginaExemplo : ContentPage
{
    /// <summary>Último endereço recebido por intent; guardado só em memória.</summary>
    public static string? UrlRecebida { get; private set; }

    /// <summary>Página em primeiro plano, para a MainActivity avisar de uma URL nova.</summary>
    public static PaginaExemplo? Atual { get; private set; }

    private readonly Label _estado = new() { Text = "Aguardando a URL de captura (intent extra url)." };
    private readonly Label _resultado = new() { Text = "Resultado: -" };
    private readonly Label _eventos = new() { Text = "Eventos: -" };
    private readonly List<string> _log = [];

    /// <summary>Liga/desliga <see cref="OpcoesCaptura.FecharNoFim"/> para o ensaio do fechamento automático.</summary>
    private readonly Switch _fecharNoFim = new() { IsToggled = true };

    public PaginaExemplo()
    {
        Atual = this;
        var liveness = new Button { Text = "Liveness" };
        var kyc = new Button { Text = "KYC" };
        var duplo = new Button { Text = "Abrir duas vezes (deve falhar a segunda)" };
        liveness.Clicked += async (_, _) => await AbrirAsync();
        kyc.Clicked += async (_, _) => await AbrirAsync();
        duplo.Clicked += async (_, _) =>
        {
            var primeira = AbrirAsync();
            await AbrirAsync();
            await primeira;
        };

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(24, 48),
                Spacing = 12,
                Children =
                {
                    _estado,
                    new HorizontalStackLayout
                    {
                        Spacing = 8,
                        Children = { _fecharNoFim, new Label { Text = "Fechar sozinha no fim", VerticalOptions = LayoutOptions.Center } },
                    },
                    liveness, kyc, duplo, _resultado, _eventos,
                },
            },
        };
        if (UrlRecebida is not null) _estado.Text = "URL recebida. Toque em Liveness ou KYC.";
    }

    /// <summary>Chamado pela MainActivity quando chega uma URL (intent inicial ou novo intent).</summary>
    public void Receber(string url)
    {
        UrlRecebida = url;
        _estado.Text = "URL recebida. Toque em Liveness ou KYC.";
    }

    internal static void GuardarUrl(string url) => UrlRecebida = url;

    // Liveness e KYC usam a mesma chamada: o produto é decidido pela URL que o backend entregou.
    private async Task AbrirAsync()
    {
        if (UrlRecebida is null)
        {
            _estado.Text = "Sem URL: entregue pelo ensaio (adb am start --es url).";
            return;
        }

        _log.Clear();
        _eventos.Text = "Eventos: -";
        var opcoes = new OpcoesCaptura
        {
#if DEBUG
            // SOMENTE ensaio local; app real não liga PermitirHostLocal nem tráfego em texto claro.
            // O ensaio no emulador pode apontar o onboarding local (localhost com adb reverse); em hml/produção o
            // padrão basta.
            PermitirHostLocal = true,
#endif
            FecharNoFim = _fecharNoFim.IsToggled,
            AoEvento = e => MainThread.BeginInvokeOnMainThread(() =>
            {
                _log.Add($"{e.Tipo}{(e.Detalhe is null ? "" : $" ({e.Detalhe})")}");
                _eventos.Text = "Eventos: " + string.Join(" > ", _log);
            }),
        };

        try
        {
            var r = await PpidCaptura.AbrirAsync(Navigation, UrlRecebida, opcoes);
            _resultado.Text = $"Resultado: {r.Tipo}{(r.Detalhe is null ? "" : $" ({r.Detalhe})")}";
        }
        catch (Exception ex)
        {
            _resultado.Text = $"Exceção: {ex.GetType().Name}";
        }
    }
}
