using Bindery.App.Camera;
using Bindery.App.Features.Library;
using Bindery.App.Features.OcrLab;
using Bindery.App.Features.Scan;
using Bindery.App.Ocr;
using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;

namespace Bindery.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .UseAndroidScanCamera()
            .ConfigureFonts(ConfigureFonts);

        builder.Services
            .AddBinderyCore()
            .AddBinderyStorage(FileSystem.AppDataDirectory)
            .AddBinderyImaging()
            .AddBinderyText()
            .AddBinderyEpub()
            .AddBinderyPipeline()
            .AddAndroidOcr()
            .AddLibraryFeature()
            .AddScanFeature()
            .AddTransient<AppShell>();

#if DEBUG
        builder.Logging.AddDebug();
        builder.Services.AddOcrLabFeature();
#endif

        return builder.Build();
    }

    private static void ConfigureFonts(IFontCollection fonts)
    {
        fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
        fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
    }
}
