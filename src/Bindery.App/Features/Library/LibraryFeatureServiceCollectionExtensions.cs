namespace Bindery.App.Features.Library;

/// <summary>
/// Registers the pages and view models of the library feature.
/// </summary>
public static class LibraryFeatureServiceCollectionExtensions
{
    public static IServiceCollection AddLibraryFeature(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddTransient<LibraryViewModel>();
        services.AddTransient<LibraryPage>();

        return services;
    }
}
