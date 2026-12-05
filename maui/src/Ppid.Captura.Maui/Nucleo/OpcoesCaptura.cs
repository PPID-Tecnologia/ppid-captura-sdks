namespace Ppid.Captura.Maui;

/// <summary>Tema pedido à página de captura. <c>Sistema</c> segue o modo escuro do aparelho.</summary>
public enum TemaCaptura { Claro, Escuro, Sistema }

/// <summary>
/// Opções de uma captura embutida. Os padrões são os de produção: só o domínio da PPID, sem hosts locais.
/// </summary>
public sealed class OpcoesCaptura
{
    /// <summary>"pt-BR", "en" ou "es". Nulo: a página segue o idioma do aparelho.</summary>
    public string? Idioma { get; init; }

    public TemaCaptura Tema { get; init; } = TemaCaptura.Sistema;

    /// <summary>Domínios aceitos para o <c>captureUrl</c>: o próprio domínio e seus subdomínios.</summary>
    public IReadOnlyList<string> HostsPermitidos { get; init; } = ["ppid.app.br"];

    /// <summary>Aceita localhost, 127.0.0.1, 10.0.2.2 (emulador Android) e *.localhost, inclusive em http e com porta. Só para desenvolvimento.</summary>
    public bool PermitirHostLocal { get; init; }

    /// <summary>Chamado a cada evento da página. Nunca recebe a URL nem o token.</summary>
    public Action<EventoCaptura>? AoEvento { get; init; }
}
