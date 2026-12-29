using Bindery.Core.Ocr;

namespace Bindery.App.Ocr;

/// <summary>
/// Registers the on-device OCR engine.
/// </summary>
public static class OcrServiceCollectionExtensions
{
    public static IServiceCollection AddAndroidOcr(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        // ML Kit, chosen in the OCR spike (#4): see docs/decisions/0001-ocr-engine.md.
        services.AddSingleton<IOcrEngine, MlKitOcrEngine>();

        return services;
    }
}
