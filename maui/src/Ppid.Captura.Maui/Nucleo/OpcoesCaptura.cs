namespace Ppid.Captura.Maui;

/// <summary>Tema pedido à página de captura. <c>Sistema</c> segue o modo escuro do aparelho.</summary>
public enum TemaCaptura { Claro, Escuro, Sistema }

/// <summary>
/// Opções de uma captura embutida. Os padrões são os de produção: só o domínio da PPID, sem hosts locais.
/// </summary>
public sealed class OpcoesCaptura
{
    /// <summary>
    /// "pt-BR", "en" ou "es", exatamente assim. Nulo: a página segue o idioma do aparelho. Outro valor faz
    /// <c>PpidCaptura.AbrirAsync</c> lançar <see cref="ArgumentException"/>.
    /// </summary>
    public string? Idioma { get; init; }

    public TemaCaptura Tema { get; init; } = TemaCaptura.Sistema;

    /// <summary>Domínios aceitos para o <c>captureUrl</c>: o próprio domínio e seus subdomínios.</summary>
    public IReadOnlyList<string> HostsPermitidos { get; init; } = ["ppid.app.br"];

    /// <summary>
    /// Aceita hosts de desenvolvimento: localhost, 127.0.0.1, 10.0.2.2 (emulador Android), ::1 e qualquer *.localhost,
    /// inclusive em http e com porta. Só para desenvolvimento.
    /// </summary>
    public bool PermitirHostLocal { get; init; }

    /// <summary>
    /// A tela fecha sozinha <see cref="AtrasoFechamentoFinal"/> depois de <c>concluida</c> ou <c>encerrada</c> (a página
    /// trava depois deles). Padrão <c>true</c>. Com <c>false</c>, a tela fica aberta até a pessoa fechar (botão da
    /// página ou voltar do sistema) ou o app chamar <c>Navigation.PopModalAsync()</c>, inclusive de dentro do
    /// <see cref="AoEvento"/>. <c>erro</c> nunca fecha a tela.
    /// </summary>
    public bool FecharNoFim { get; init; } = true;

    /// <summary>Espera entre o evento final e o fechamento automático, para a pessoa ver a mensagem da página.</summary>
    public static readonly TimeSpan AtrasoFechamentoFinal = TimeSpan.FromSeconds(2);

    /// <summary>Chamado a cada evento da página. Nunca recebe a URL nem o token.</summary>
    public Action<EventoCaptura>? AoEvento { get; init; }
}
