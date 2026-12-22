using Bindery.App.Features.Library;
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
            .ConfigureFonts(ConfigureFonts);

        builder.Services
            .AddBinderyCore()
            .AddBinderyStorage(FileSystem.AppDataDirectory)
            .AddBinderyImaging()
            .AddBinderyText()
            .AddBinderyEpub()
            .AddBinderyPipeline()
            .AddLibraryFeature()
            .AddTransient<AppShell>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }

    private static void ConfigureFonts(IFontCollection fonts)
    {
        fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
        fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
    }
}
