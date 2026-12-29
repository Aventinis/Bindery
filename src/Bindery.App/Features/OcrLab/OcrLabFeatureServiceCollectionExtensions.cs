namespace Bindery.App.Features.OcrLab;

/// <summary>
/// Registers the debug-only OCR lab and its Shell route.
/// </summary>
public static class OcrLabFeatureServiceCollectionExtensions
{
    public const string Route = "ocrlab";

    public static IServiceCollection AddOcrLabFeature(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddTransient<OcrLabViewModel>();
        services.AddTransient<OcrLabPage>();
        Routing.RegisterRoute(Route, typeof(OcrLabPage));

        return services;
    }
}
