using Android.Webkit;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using AWebView = Android.Webkit.WebView;

namespace Ppid.Captura.Maui;

/// <summary>
/// Repassa à página da captura a câmera e a localização depois de pedi-las ao sistema, e abre o seletor de arquivos
/// do sistema para o documento do KYC (<see cref="SeletorDeArquivo"/>, sem cópia em disco). Só a origem da captura
/// (esquema, host e porta) recebe permissão.
/// O console da página não vai ao logcat fora de DEBUG.
/// </summary>
internal sealed class CapturaChromeClient(WebViewHandler handler) : MauiWebChromeClient(handler)
{
    private readonly WeakReference<WebViewHandler> _handler = new(handler);

    private bool DaCaptura(string? origem)
    {
        if (!_handler.TryGetTarget(out var h) || h.VirtualView is not CapturaWebView vista) return false;
        if (!Uri.TryCreate(origem, UriKind.Absolute, out var o)) return false;
        var c = vista.Captura;
        return string.Equals(o.Scheme, c.Scheme, StringComparison.Ordinal)
            && string.Equals(o.Host, c.Host, StringComparison.OrdinalIgnoreCase)
            && o.Port == c.Port;
    }

    public override void OnPermissionRequest(PermissionRequest? request)
    {
        if (request is null) return;
        var recursos = request.GetResources() ?? [];
        if (!DaCaptura(request.Origin?.ToString()) || !recursos.Contains(PermissionRequest.ResourceVideoCapture))
        {
            request.Deny();
            return;
        }

        MainThread.BeginInvokeOnMainThread(async () =>
        {
            var camera = await PedirAsync<Permissions.Camera>();
            // Só a câmera: a página não usa microfone.
            if (camera == PermissionStatus.Granted) request.Grant([PermissionRequest.ResourceVideoCapture]);
            else request.Deny();
        });
    }

    public override void OnGeolocationPermissionsShowPrompt(string? origin, GeolocationPermissions.ICallback? callback)
    {
        if (callback is null) return;
        if (!DaCaptura(origin))
        {
            callback.Invoke(origin, false, false);
            return;
        }

        MainThread.BeginInvokeOnMainThread(async () =>
        {
            var local = await PedirAsync<Permissions.LocationWhenInUse>();
            // retain=false: a decisão não fica guardada no WebView.
            callback.Invoke(origin, local == PermissionStatus.Granted, false);
        });
    }

    public override bool OnShowFileChooser(AWebView? webView, IValueCallback? filePathCallback, FileChooserParams? fileChooserParams)
    {
        if (filePathCallback is null) return false;
        // Daqui em diante o callback é sempre respondido (arquivo ou null), então devolve true.
        SeletorDeArquivo.Abrir(filePathCallback, fileChooserParams);
        return true;
    }

    public override bool OnConsoleMessage(ConsoleMessage? consoleMessage)
    {
#if DEBUG
        if (consoleMessage is not null)
            Android.Util.Log.Debug("PpidCaptura", $"{consoleMessage.InvokeMessageLevel()}: {consoleMessage.Message()}");
#endif
        // true: o próprio WebView não registra o console no logcat.
        return true;
    }

    private static async Task<PermissionStatus> PedirAsync<T>() where T : Permissions.BasePermission, new()
    {
        try
        {
            var atual = await Permissions.CheckStatusAsync<T>();
            return atual == PermissionStatus.Granted ? atual : await Permissions.RequestAsync<T>();
        }
        catch (Exception)
        {
            return PermissionStatus.Denied;
        }
    }
}
