using Android.App;
using Android.Webkit;
using AndroidX.Core.View;
using Microsoft.Maui.Handlers;
using AWebView = Android.Webkit.WebView;

// Permissões que a página da captura usa (câmera da Liveness e do documento, localização do KYC). Vão para o
// manifesto do app que usa o pacote. A câmera não é obrigatória para instalar o app.
[assembly: UsesPermission(Android.Manifest.Permission.Camera)]
[assembly: UsesPermission(Android.Manifest.Permission.AccessFineLocation)]
[assembly: UsesPermission(Android.Manifest.Permission.AccessCoarseLocation)]
[assembly: UsesFeature("android.hardware.camera", Required = false)]

namespace Ppid.Captura.Maui;

/// <summary>
/// Configuração do WebView da captura no Android. Só o <see cref="CapturaWebView"/> é afetado; os outros WebViews do app
/// seguem o padrão do MAUI. Sem interface JavaScript exposta à página e sem depuração remota fora de DEBUG.
/// </summary>
internal static class ConfiguracaoAndroid
{
    public static void Registrar() =>
        WebViewHandler.Mapper.AppendToMapping("PpidCaptura", (handler, view) =>
        {
            if (view is CapturaWebView && handler is WebViewHandler h) Configurar(h);
        });

    private static void Configurar(WebViewHandler handler)
    {
        var web = handler.PlatformView;
#if DEBUG
        AWebView.SetWebContentsDebuggingEnabled(true);
#endif
        var s = web.Settings;
        s.JavaScriptEnabled = true;
        s.DomStorageEnabled = true;
        s.MediaPlaybackRequiresUserGesture = false;
        s.SetGeolocationEnabled(true);
        // Sem cache do conteúdo: cada abertura busca a página de novo.
        s.CacheMode = CacheModes.NoCache;

        web.SetWebViewClient(new CapturaWebViewClient(handler));
        web.SetWebChromeClient(new CapturaChromeClient(handler));
    }

    /// <summary>Limpa cache e cookies e destrói o WebView nativo, encerrando câmera e microfone da página.</summary>
    public static void Liberar(AWebView web)
    {
        web.StopLoading();
        web.ClearCache(true);
        web.ClearHistory();
        CookieManager.Instance?.RemoveAllCookies(null);
        CookieManager.Instance?.Flush();
        // Destrói depois que o MAUI terminar de desligar o handler (que ainda chama o WebView nesta passagem).
        web.Post(() =>
        {
            web.RemoveAllViews();
            web.Destroy();
        });
    }
}

public static partial class MauiAppBuilderExtensions
{
    static partial void RegistrarPlataforma() => ConfiguracaoAndroid.Registrar();
}

internal sealed partial class CapturaPage
{
    private Android.Views.Window? _janelaBordaABorda;

    partial void EntrarBordaABorda()
    {
        if (_janelaBordaABorda is not null) return;
        var janela = Platform.CurrentActivity?.Window;
        if (janela is null) return;
        WindowCompat.SetDecorFitsSystemWindows(janela, false);
        _janelaBordaABorda = janela;
    }

    partial void SairBordaABorda()
    {
        if (_janelaBordaABorda is null) return;
        WindowCompat.SetDecorFitsSystemWindows(_janelaBordaABorda, true);
        _janelaBordaABorda = null;
    }

    partial void LiberarPlataforma(IElementHandler antigo)
    {
        if (antigo.PlatformView is AWebView web) ConfiguracaoAndroid.Liberar(web);
    }
}
