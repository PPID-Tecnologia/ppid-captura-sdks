namespace Ppid.Captura.Maui;

/// <summary>
/// Registro do SDK no <c>MauiProgram</c>. O mapper do WebView é global no MAUI, então o SDK só configura o WebView
/// da própria tela de captura (<see cref="CapturaWebView"/>); os outros WebViews do app ficam como estão.
/// </summary>
public static partial class MauiAppBuilderExtensions
{
    private static readonly object Trava = new();

    internal static bool Registrado { get; private set; }

    public static MauiAppBuilder UsePpidCaptura(this MauiAppBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        lock (Trava)
        {
            if (!Registrado)
            {
                RegistrarPlataforma();
                Registrado = true;
            }
        }
        // O ciclo de vida é do builder (o mapper é global): cada builder que usa o SDK registra o seu.
        RegistrarCiclo(builder);
        return builder;
    }

    /// <summary>Implementado por plataforma (Platforms/Android); sem implementação, não faz nada.</summary>
    static partial void RegistrarPlataforma();

    /// <summary>Eventos de ciclo de vida da plataforma (resultado do seletor de arquivos no Android).</summary>
    static partial void RegistrarCiclo(MauiAppBuilder builder);
}
