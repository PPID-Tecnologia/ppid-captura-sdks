using Ppid.Captura.Maui;

namespace Exemplo.Maui;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
        builder.UsePpidCaptura();
        return builder.Build();
    }
}
