namespace Ppid.Captura.Maui;

/// <summary>
/// Lê o <c>accept</c> do <c>&lt;input type="file"&gt;</c> da página para o seletor de arquivos do sistema. O WebView do
/// Android, ao montar o seletor, usa só o primeiro tipo do <c>accept</c>; o SDK repassa todos os tipos MIME.
/// Extensões (<c>.pdf</c>) e entradas vazias são ignoradas: o seletor do Android filtra só por tipo MIME.
/// </summary>
public static class TiposAceitos
{
    /// <summary>Tipos MIME distintos, em minúsculas, na ordem em que aparecem. Vazio: aceita qualquer arquivo.</summary>
    public static IReadOnlyList<string> Normalizar(IEnumerable<string?>? aceitos)
    {
        if (aceitos is null) return [];
        return aceitos
            .Where(a => a is not null)
            .SelectMany(a => a!.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Where(a => a.Contains('/'))
            .Select(a => a.ToLowerInvariant())
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }
}
