using Bindery.App.Camera;
using Bindery.App.Export;
using Bindery.App.Features.BookDetails;
using Bindery.App.Features.Chapters;
using Bindery.App.Features.Export;
using Bindery.App.Features.Library;
using Bindery.App.Features.OcrLab;
using Bindery.App.Features.Pages;
using Bindery.App.Features.Reader;
using Bindery.App.Features.Review;
using Bindery.App.Features.Scan;
using Bindery.App.Features.Split;
using Bindery.App.Logging;
using Bindery.App.Ocr;
using Bindery.App.Processing;
using Bindery.App.Resources.Styles;
using Bindery.App.Services;
using Bindery.Core.Scanning;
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
            .UseAndroidProcessingService()
            .ConfigureFonts(ConfigureFonts);

        builder.Services
            .AddBinderyCore()
            .AddBinderyStorage(FileSystem.AppDataDirectory)
            .AddBinderyImaging()
            .AddBinderyText()
            .AddBinderyEpub()
            .AddBinderyPipeline(Path.Combine(FileSystem.CacheDirectory, "processing"))
            .AddAndroidOcr()
            .AddAndroidExport()
            .AddLibraryFeature()
            .AddScanFeature()
            .AddPagesFeature()
            .AddSplitFeature()
            .AddBookDetailsFeature()
            .AddChaptersFeature()
            .AddReviewFeature()
            .AddExportFeature()
            .AddReaderFeature()
            .AddSingleton<StartupMaintenance>()
            .AddSingleton(Preferences.Default)
            .AddSingleton<IScanSessionStore, PreferencesScanSessionStore>()
            .AddTransient<AppShell>();

#if DEBUG
        builder.Logging.AddDebug();
        builder.Logging.AddAndroidLog(LogLevel.Debug);
        builder.Services.AddOcrLabFeature();
#else
        builder.Logging.AddAndroidLog(LogLevel.Warning);
#endif

        return builder.Build();
    }

    private static void ConfigureFonts(IFontCollection fonts)
    {
        fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
        fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
        fonts.AddFont("MaterialSymbolsOutlined.ttf", IconGlyphs.FontFamily);
    }
}
