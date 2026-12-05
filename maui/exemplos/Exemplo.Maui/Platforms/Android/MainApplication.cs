using Android.App;
using Android.Runtime;

namespace Exemplo.Maui;

// SOMENTE ensaio local; app real não liga PermitirHostLocal nem tráfego em texto claro.
// O texto claro (http para localhost, com adb reverse) fica só no Debug; o Release não o permite.
#if DEBUG
[Application(UsesCleartextTraffic = true)]
#else
[Application]
#endif
public class MainApplication(IntPtr handle, JniHandleOwnership ownership) : MauiApplication(handle, ownership)
{
    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
