using Bindery.Core.Imaging;
using Bindery.Imaging.Pictures;
using Bindery.Imaging.Preparation;
using Bindery.Imaging.Sharpness;
using Bindery.Imaging.Splitting;
using Bindery.Imaging.Thumbnails;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers the services of the <c>Bindery.Imaging</c> library.
/// </summary>
public static class BinderyImagingServiceCollectionExtensions
{
    /// <summary>
    /// Adds all services of <c>Bindery.Imaging</c> to the service collection.
    /// </summary>
    /// <param name="services">The service collection to add the services to.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddBinderyImaging(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<IThumbnailRenderer, SkiaThumbnailRenderer>();
        services.AddSingleton<IGutterDetector, SkiaGutterDetector>();
        services.AddSingleton<ISharpnessMeter, SkiaSharpnessMeter>();
        services.AddSingleton<IPagePreparer, SkiaPagePreparer>();
        services.AddSingleton<IPictureRegionFinder, SkiaPictureRegionFinder>();
        services.AddSingleton<ISpreadPictureRenderer, SkiaSpreadPictureRenderer>();

        return services;
    }
}
