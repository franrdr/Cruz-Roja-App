using Microsoft.Extensions.Logging;
using CruzRojaSyE.UI.Services;
using CruzRojaSyE.Services;

namespace CruzRojaSyE;

public static class MauiProgram
{
    /// <summary>
    /// Dirección de la API. En desarrollo apunta al ordenador local
    /// (el emulador de Android ve el ordenador como 10.0.2.2).
    /// TODO: dirección del servidor de producción cuando esté desplegado.
    /// </summary>
    private static Uri UrlApi =>
#if DEBUG && ANDROID
        new("http://10.0.2.2:5080/");
#elif DEBUG
        new("http://localhost:5080/");
#else
        new("https://api.cruzrojasye.example/");
#endif

    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });

        builder.Services.AddMauiBlazorWebView();

        // Servicios de la interfaz compartida (CruzRojaSyE.UI)
        builder.Services.AddCruzRojaSyEUI(UrlApi);
        builder.Services.AddSingleton<IAlmacenTokens, AlmacenTokensSeguro>();
        builder.Services.AddSingleton<IFormFactor, FormFactor>();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
