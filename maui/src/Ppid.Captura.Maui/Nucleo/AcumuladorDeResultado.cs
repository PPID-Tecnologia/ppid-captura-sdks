namespace Ppid.Captura.Maui;

/// <summary>
/// Guarda o resultado que a captura entrega ao fechar, a partir dos eventos da página. Vale o último evento final, com
/// uma exceção: <see cref="TipoResultado.Concluida"/> é definitivo. Se o WebView for recriado e recarregar o token já
/// usado, a página pode mandar depois um <c>encerrada</c> ou <c>erro</c>, que não apaga a conclusão.
/// Sem evento final, o resultado é <see cref="TipoResultado.Fechada"/>.
/// </summary>
public sealed class AcumuladorDeResultado
{
    private ResultadoCaptura? _final;

    /// <summary>Resultado a entregar se a tela fechar agora.</summary>
    public ResultadoCaptura Resultado => _final ?? new ResultadoCaptura(TipoResultado.Fechada, null);

    /// <summary>
    /// Registra um evento da página. Devolve <c>true</c> quando o evento encerra a captura do lado da página
    /// (<c>concluida</c> ou <c>encerrada</c>: a página trava depois deles) e a tela pode fechar sozinha; <c>erro</c>
    /// não trava (a página pode tentar de novo), então nunca fecha a tela.
    /// </summary>
    public bool Registrar(EventoCaptura evento)
    {
        ArgumentNullException.ThrowIfNull(evento);
        var tipo = evento.Tipo switch
        {
            TipoEvento.Concluida => TipoResultado.Concluida,
            TipoEvento.Encerrada => TipoResultado.Encerrada,
            TipoEvento.Erro => TipoResultado.Erro,
            _ => (TipoResultado?)null,
        };
        if (tipo is null) return false;

        if (_final?.Tipo != TipoResultado.Concluida)
            _final = new ResultadoCaptura(tipo.Value, evento.Detalhe);

        return tipo is TipoResultado.Concluida or TipoResultado.Encerrada;
    }
}
