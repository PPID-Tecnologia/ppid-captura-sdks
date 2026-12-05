namespace Ppid.Captura.Maui;

/// <summary>
/// Ponto de entrada do SDK: abre a captura da PPID numa tela modal própria e devolve o resultado quando ela fecha.
/// O app recebe o <c>captureUrl</c> do próprio backend; o SDK só o valida, abre e observa os eventos da página.
/// </summary>
public static class PpidCaptura
{
    /// <summary>
    /// Abre a captura em tela cheia. A validação do <paramref name="captureUrl"/> acontece antes de abrir: endereço
    /// inválido ou fora dos hosts permitidos lança <see cref="ArgumentException"/> e nada é exibido.
    /// Uma captura por vez: chamar de novo enquanto outra está aberta (toque duplo, por exemplo) faz a
    /// <see cref="Task"/> devolvida falhar com <see cref="InvalidOperationException"/>, sem abrir outra tela.
    /// </summary>
    /// <returns>
    /// Ao fechar: o último evento final da página (<see cref="TipoResultado.Concluida"/>,
    /// <see cref="TipoResultado.Encerrada"/> ou <see cref="TipoResultado.Erro"/>), sendo
    /// <see cref="TipoResultado.Concluida"/> definitivo (nenhum evento depois o substitui), ou
    /// <see cref="TipoResultado.Fechada"/> se nenhum houve. A tela fecha sozinha depois de concluída ou encerrada
    /// (<see cref="OpcoesCaptura.FecharNoFim"/>).
    /// </returns>
    public static Task<ResultadoCaptura> AbrirAsync(INavigation navegacao, string captureUrl, OpcoesCaptura? opcoes = null)
    {
        ArgumentNullException.ThrowIfNull(navegacao);
        if (!MauiAppBuilderExtensions.Registrado)
            throw new InvalidOperationException("Chame builder.UsePpidCaptura() no MauiProgram antes de abrir a captura.");

        var o = opcoes ?? new OpcoesCaptura();
        var captura = UrlDeCaptura.Validar(captureUrl, o);
        var escuro = Application.Current?.RequestedTheme == AppTheme.Dark;
        var url = UrlDeCaptura.Montar(captura, o, escuro);

        return AbrirValidadaAsync(navegacao, captura, url, o);
    }

    /// <summary>
    /// Há uma captura aberta. Lido e escrito só na thread principal. Duas capturas ao mesmo tempo não são permitidas:
    /// a câmera, o seletor de arquivos pendente e o modo borda a borda da janela são únicos.
    /// </summary>
    private static bool _aberta;

    private static async Task<ResultadoCaptura> AbrirValidadaAsync(INavigation navegacao, Uri captura, Uri url, OpcoesCaptura o)
    {
        var pagina = await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            if (_aberta)
                throw new InvalidOperationException("Já há uma captura da PPID aberta; aguarde o resultado dela antes de abrir outra.");
            _aberta = true;

            CapturaPage? p = null;
            try
            {
                p = new CapturaPage(captura, url, o) { AoCompletar = () => _aberta = false };
                await navegacao.PushModalAsync(p, animated: true);
            }
            catch
            {
                // Qualquer falha antes de a tela abrir (construção ou push) libera a vaga.
                try { p?.Descartar(); }
                finally { _aberta = false; }
                throw;
            }
            return p;
        });
        return await pagina.Resultado;
    }
}
