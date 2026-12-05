using System.Runtime.Versioning;
using Android.Webkit;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using AWebView = Android.Webkit.WebView;

namespace Ppid.Captura.Maui;

/// <summary>
/// Cliente do WebView da captura. O quadro principal segue pelo <c>Navigating</c> do MAUI (onde a
/// <see cref="CapturaPage"/> classifica). Subquadros não passam por lá: o MAUI não distingue quadros, e um iframe de
/// fora abriria o navegador; aqui eles só carregam a origem da captura. Se o processo de renderização morrer, avisa a
/// página para recriar o WebView em vez de derrubar o app.
/// </summary>
internal sealed class CapturaWebViewClient(WebViewHandler handler) : MauiWebViewClient(handler)
{
    private readonly WeakReference<WebViewHandler> _handler = new(handler);

    private CapturaWebView? Vista =>
        _handler.TryGetTarget(out var h) ? h.VirtualView as CapturaWebView : null;

    public override bool ShouldOverrideUrlLoading(AWebView? view, IWebResourceRequest? request)
    {
        if (request is { IsForMainFrame: false })
        {
            var captura = Vista?.Captura;
            var carregar = captura is not null
                && Uri.TryCreate(request.Url?.ToString(), UriKind.Absolute, out var alvo)
                && Navegacao.Classificar(captura, alvo) == Destino.Carregar;
            return !carregar;
        }
        return base.ShouldOverrideUrlLoading(view, request);
    }

    [SupportedOSPlatform("android26.0")]
    public override bool OnRenderProcessGone(AWebView? view, RenderProcessGoneDetail? detail)
    {
        if (Vista?.AoPerderRenderizador is { } recriar)
        {
            recriar();
            return true;
        }
        return base.OnRenderProcessGone(view, detail);
    }
}
