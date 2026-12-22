namespace Bindery.App.Features.Scan;

/// <summary>
/// Registers the page and view model of the scan feature and its navigation route.
/// </summary>
public static class ScanFeatureServiceCollectionExtensions
{
    /// <summary>Shell route of the scan screen; expects <see cref="ScanViewModel.BookIdParameter"/>.</summary>
    public const string Route = "scan";

    public static IServiceCollection AddScanFeature(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddTransient<ScanViewModel>();
        services.AddTransient<ScanPage>();
        Routing.RegisterRoute(Route, typeof(ScanPage));

        return services;
    }

    /// <summary>Returns the navigation target that opens the scan screen for a book.</summary>
    public static string GetRoute(Guid bookId)
    {
        return $"{Route}?{ScanViewModel.BookIdParameter}={bookId:D}";
    }
}
