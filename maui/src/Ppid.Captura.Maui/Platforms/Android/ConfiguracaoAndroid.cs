using Android.App;
using Android.Webkit;
using AndroidX.Core.View;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.LifecycleEvents;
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

    /// <summary>Recebe o resultado do seletor de arquivos (<see cref="SeletorDeArquivo"/>) pelo ciclo de vida do MAUI.</summary>
    public static void RegistrarCiclo(MauiAppBuilder builder) =>
        builder.ConfigureLifecycleEvents(eventos =>
            eventos.AddAndroid(android => android.OnActivityResult(SeletorDeArquivo.AoResultado)));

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

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<AWebView, object> Liberados = new();

    /// <summary>
    /// Destrói o WebView nativo, encerrando a câmera da página, e responde como cancelado um seletor de arquivos aberto.
    /// Não limpa cache nem cookies: no Android eles valem para todos os WebViews do app, e a página não guarda nada
    /// (o token fica só em memória; o conteúdo já não vai ao cache, <see cref="CacheModes.NoCache"/>).
    /// </summary>
    public static void Liberar(AWebView web)
    {
        // Uma vez por WebView: o desligamento direto e o HandlerChanging podem chegar os dois.
        if (!Liberados.TryAdd(web, Liberados)) return;
        SeletorDeArquivo.Cancelar();
        web.StopLoading();
        web.ClearHistory();
        // Destrói depois que o MAUI terminar de desligar o handler (que ainda chama o WebView nesta passagem). Post no
        // looper principal, não na view: View.Post numa view já desanexada fica na fila dela e nunca roda.
        new Android.OS.Handler(Android.OS.Looper.MainLooper!).Post(() =>
        {
            web.RemoveAllViews();
            web.Destroy();
        });
    }
}

public static partial class MauiAppBuilderExtensions
{
    static partial void RegistrarPlataforma() => ConfiguracaoAndroid.Registrar();

    static partial void RegistrarCiclo(MauiAppBuilder builder) => ConfiguracaoAndroid.RegistrarCiclo(builder);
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

    partial void LiberarPlataforma(object nativo)
    {
        if (nativo is AWebView web) ConfiguracaoAndroid.Liberar(web);
    }
}
