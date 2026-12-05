using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;

namespace Exemplo.Maui;

// Exportada e com Name explícito para o ensaio chamar: adb shell am start -n <app>/<Name> --es url '<captureUrl>'.
[Activity(Name = "br.com.ppid.captura.exemplo.MainActivity", Exported = true, Theme = "@style/Maui.SplashTheme", MainLauncher = true,
    LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        Receber(Intent);
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        Receber(intent);
    }

    private static void Receber(Intent? intent)
    {
        var url = intent?.GetStringExtra("url");
        if (string.IsNullOrEmpty(url)) return;
        PaginaExemplo.GuardarUrl(url);
        if (PaginaExemplo.Atual is { } p) MainThread.BeginInvokeOnMainThread(() => p.Receber(url));
    }
}
