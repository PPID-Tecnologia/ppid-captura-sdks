using Android.App;
using Android.Content;
using Android.Webkit;

namespace Ppid.Captura.Maui;

/// <summary>
/// Seletor de arquivos do documento do KYC pelo intent nativo do WebView
/// (<see cref="WebChromeClient.FileChooserParams.CreateIntent"/>), com o resultado lido por
/// <see cref="WebChromeClient.FileChooserParams.ParseResult"/>. A página recebe o <c>content://</c> do provedor do
/// sistema: o documento não é copiado para o disco do app (o <c>FilePicker</c> do MAUI copiaria para o cache e nunca
/// apagaria). O resultado da atividade chega pelo ciclo de vida do MAUI, registrado em <c>UsePpidCaptura</c>.
/// Uma captura por vez, então há no máximo um seletor pendente; o callback do WebView é respondido exatamente uma vez.
/// </summary>
internal static class SeletorDeArquivo
{
    /// <summary>Código do pedido; abaixo de 0xFFFF, limite do <c>FragmentActivity</c> do AndroidX.</summary>
    private const int Codigo = 0x5050;

    private static IValueCallback? _pendente;

    /// <summary>Abre o seletor do sistema. Sem atividade ou sem seletor instalado, responde como cancelado.</summary>
    public static void Abrir(IValueCallback callback, WebChromeClient.FileChooserParams? parametros)
    {
        // Um pedido novo substitui o pendente (que é respondido como cancelado, para o WebView liberar o anterior).
        Cancelar();

        if (parametros is null || Platform.CurrentActivity is not Activity atividade)
        {
            Responder(callback, null);
            return;
        }

        try
        {
            var intent = parametros.CreateIntent()
                ?? throw new InvalidOperationException("Seletor de arquivos indisponível.");
            // O CreateIntent usa só o primeiro tipo do accept; com mais de um, o seletor recebe todos.
            var tipos = TiposAceitos.Normalizar(parametros.GetAcceptTypes());
            if (tipos.Count > 1)
            {
                intent.SetType("*/*");
                intent.PutExtra(Intent.ExtraMimeTypes, tipos.ToArray());
            }
            _pendente = callback;
            atividade.StartActivityForResult(intent, Codigo);
        }
        catch (Exception)
        {
            // Sem seletor (ActivityNotFoundException) ou atividade indisponível: responde como cancelado.
            if (ReferenceEquals(_pendente, callback)) _pendente = null;
            Responder(callback, null);
        }
    }

    /// <summary>Resultado da atividade, entregue pelo ciclo de vida do MAUI.</summary>
    public static void AoResultado(Activity atividade, int codigo, Result resultado, Intent? dados)
    {
        if (codigo != Codigo) return;
        // Tira o pendente antes de responder: o WebView recusa uma segunda resposta ao mesmo callback.
        var callback = Interlocked.Exchange(ref _pendente, null);
        if (callback is null) return;

        Java.Lang.Object? valor = null;
        try
        {
            var uris = WebChromeClient.FileChooserParams.ParseResult((int)resultado, dados);
            if (uris is { Length: > 0 }) valor = Java.Lang.Object.FromArray(uris);
        }
        catch (Exception)
        {
            // Resultado ilegível: responde como cancelado.
        }
        Responder(callback, valor);
    }

    /// <summary>Responde como cancelado o seletor pendente, se houver (WebView desligado ou pedido novo).</summary>
    public static void Cancelar()
    {
        var callback = Interlocked.Exchange(ref _pendente, null);
        if (callback is not null) Responder(callback, null);
    }

    /// <summary>null = cancelado; o WebView exige uma resposta para liberar o próximo seletor.</summary>
    private static void Responder(IValueCallback callback, Java.Lang.Object? valor)
    {
        try
        {
            callback.OnReceiveValue(valor);
        }
        catch (Exception)
        {
            // WebView já destruído: não há a quem responder.
        }
    }
}
