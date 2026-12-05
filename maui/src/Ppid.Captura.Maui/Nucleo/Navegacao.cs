namespace Ppid.Captura.Maui;

public enum Destino { Carregar, Evento, Externo, Bloquear }

/// <summary>
/// Decide o que fazer com cada navegação do WebView. A página avisa o app navegando para
/// <c>/onboarding/eventos/&lt;evento&gt;</c> no próprio host; o SDK intercepta antes de carregar.
/// </summary>
public static class Navegacao
{
    private const string PrefixoEventos = "/onboarding/eventos/";

    public static Destino Classificar(Uri captura, Uri alvo)
    {
        ArgumentNullException.ThrowIfNull(captura);
        ArgumentNullException.ThrowIfNull(alvo);

        // javascript:, intent:, file:, data:, about:… nunca carregam.
        if (alvo.Scheme is not ("http" or "https")) return Destino.Bloquear;

        var mesmaOrigem = string.Equals(alvo.Scheme, captura.Scheme, StringComparison.Ordinal)
            && string.Equals(alvo.Host, captura.Host, StringComparison.OrdinalIgnoreCase)
            && alvo.Port == captura.Port;

        if (mesmaOrigem)
            return alvo.AbsolutePath.StartsWith(PrefixoEventos, StringComparison.Ordinal)
                ? Destino.Evento
                : Destino.Carregar;

        // Fora da origem da captura: só https vai ao navegador do aparelho; http puro é bloqueado.
        return alvo.Scheme == "https" ? Destino.Externo : Destino.Bloquear;
    }

    /// <summary>
    /// Lê o evento do caminho <c>/onboarding/eventos/&lt;evento&gt;</c>. Não confere a origem: o chamador deve
    /// chamar <see cref="Classificar"/> antes e só ler quando o destino for <see cref="Destino.Evento"/>.
    /// </summary>
    public static EventoCaptura? LerEvento(Uri alvo)
    {
        ArgumentNullException.ThrowIfNull(alvo);
        var caminho = alvo.AbsolutePath;
        if (!caminho.StartsWith(PrefixoEventos, StringComparison.Ordinal)) return null;

        var nome = caminho[PrefixoEventos.Length..];
        return nome switch
        {
            "pronta" => new EventoCaptura(TipoEvento.Pronta, null),
            "concluida" => new EventoCaptura(TipoEvento.Concluida, null),
            "encerrada" => new EventoCaptura(TipoEvento.Encerrada, Parametro(alvo, "motivo")),
            "erro" => new EventoCaptura(TipoEvento.Erro, Parametro(alvo, "codigo")),
            "fechar" => new EventoCaptura(TipoEvento.Fechar, null),
            _ => null,
        };
    }

    /// <summary>
    /// Endereço sem o fragmento (nem o <c>#</c> final), para abrir no navegador do aparelho: o fragmento é da página e
    /// nunca sai do WebView.
    /// </summary>
    public static Uri SemFragmento(Uri alvo)
    {
        ArgumentNullException.ThrowIfNull(alvo);
        return new Uri(alvo.GetComponents(UriComponents.AbsoluteUri & ~UriComponents.Fragment, UriFormat.UriEscaped));
    }

    private static string? Parametro(Uri uri, string nome)
    {
        foreach (var par in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var i = par.IndexOf('=');
            if (i > 0 && par[..i] == nome)
                return Uri.UnescapeDataString(par[(i + 1)..].Replace('+', ' '));
        }
        return null;
    }
}
