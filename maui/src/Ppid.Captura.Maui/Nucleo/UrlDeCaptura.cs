namespace Ppid.Captura.Maui;

/// <summary>
/// Valida o <c>captureUrl</c> recebido do backend do cliente e monta a URL aberta no WebView.
/// O token vive só no fragmento (<c>#t=…</c>): fragmento não vai ao servidor nem a logs de rede.
/// </summary>
public static class UrlDeCaptura
{
    /// <summary>
    /// Hosts de desenvolvimento aceitos com <see cref="OpcoesCaptura.PermitirHostLocal"/>: localhost, 127.0.0.1,
    /// 10.0.2.2 (emulador Android), ::1 e qualquer *.localhost. Sem a opção, nenhum deles passa.
    /// </summary>
    internal static bool EhHostLocal(string host) =>
        host is "localhost" or "127.0.0.1" or "10.0.2.2" or "[::1]" or "::1"
        || host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase);

    /// <summary>Idiomas que a página da captura aceita em <c>lang</c>.</summary>
    private static readonly string[] Idiomas = ["pt-BR", "en", "es"];

    /// <summary>
    /// Confere o <c>captureUrl</c> e as opções antes de abrir. Lança <see cref="ArgumentException"/> se o endereço não
    /// for https num host permitido (ou local, com <see cref="OpcoesCaptura.PermitirHostLocal"/>), tiver credenciais,
    /// porta fora de host local ou não tiver exatamente um token <c>#t=</c>; ou se <see cref="OpcoesCaptura.Idioma"/>
    /// não for nulo nem exatamente "pt-BR", "en" ou "es".
    /// </summary>
    public static Uri Validar(string captureUrl, OpcoesCaptura o)
    {
        ArgumentNullException.ThrowIfNull(o);
        if (o.Idioma is not null && !Idiomas.Contains(o.Idioma, StringComparer.Ordinal))
            throw new ArgumentException("Idioma precisa ser \"pt-BR\", \"en\" ou \"es\".", nameof(o));

        if (string.IsNullOrWhiteSpace(captureUrl) || !Uri.TryCreate(captureUrl, UriKind.Absolute, out var uri))
            throw new ArgumentException("captureUrl inválido.", nameof(captureUrl));

        if (!string.IsNullOrEmpty(uri.UserInfo))
            throw new ArgumentException("captureUrl não pode conter credenciais no endereço.", nameof(captureUrl));

        var host = uri.Host.ToLowerInvariant();
        var local = o.PermitirHostLocal && EhHostLocal(host);

        if (local)
        {
            if (uri.Scheme is not ("http" or "https"))
                throw new ArgumentException("captureUrl com esquema não permitido.", nameof(captureUrl));
        }
        else
        {
            if (uri.Scheme != "https")
                throw new ArgumentException("captureUrl precisa usar https.", nameof(captureUrl));
            if (!uri.IsDefaultPort)
                throw new ArgumentException("captureUrl com porta só é aceito em host local.", nameof(captureUrl));
            if (!HostPermitido(host, o.HostsPermitidos))
                throw new ArgumentException("captureUrl fora dos hosts permitidos.", nameof(captureUrl));
        }

        LerToken(uri, nameof(captureUrl));

        return uri;
    }

    public static Uri Montar(Uri captureUrl, OpcoesCaptura o, bool temaEscuroDoSistema)
    {
        ArgumentNullException.ThrowIfNull(captureUrl);
        ArgumentNullException.ThrowIfNull(o);

        var token = LerToken(captureUrl, nameof(captureUrl));

        var partes = new List<string> { $"t={token}", "modo=embutido" };
        if (!string.IsNullOrEmpty(o.Idioma)) partes.Add($"lang={Uri.EscapeDataString(o.Idioma)}");
        var escuro = o.Tema switch
        {
            TemaCaptura.Escuro => true,
            TemaCaptura.Claro => false,
            _ => temaEscuroDoSistema,
        };
        partes.Add(escuro ? "tema=escuro" : "tema=claro");

        // O token é reaproveitado como veio (já codificado); só o fragmento é reescrito.
        return new Uri(captureUrl.GetLeftPart(UriPartial.Query) + "#" + string.Join('&', partes));
    }

    /// <summary>Exige exatamente um <c>t</c> não vazio no fragmento; ausente, vazio ou repetido é recusado.</summary>
    private static string LerToken(Uri uri, string parametro)
    {
        var ts = LerFragmento(uri.Fragment).Where(p => p.Nome == "t").ToList();
        if (ts.Count != 1 || ts[0].Valor.Length == 0)
            throw new ArgumentException("captureUrl precisa ter um único token (#t=) não vazio no fragmento.", parametro);
        return ts[0].Valor;
    }

    private static bool HostPermitido(string host, IReadOnlyList<string> permitidos) =>
        permitidos.Any(p =>
        {
            var d = p.Trim().ToLowerInvariant();
            return d.Length > 0 && (host == d || host.EndsWith("." + d, StringComparison.Ordinal));
        });

    private static IEnumerable<(string Nome, string Valor)> LerFragmento(string fragmento) =>
        fragmento.TrimStart('#').Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(par =>
            {
                var i = par.IndexOf('=');
                return i < 0 ? (par, "") : (par[..i], par[(i + 1)..]);
            });
}
