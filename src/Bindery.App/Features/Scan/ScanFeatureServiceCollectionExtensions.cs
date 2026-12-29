namespace Bindery.App.Features.Scan;

/// <summary>
/// Registers the page and view model of the scan feature and its navigation route.
/// </summary>
public static class ScanFeatureServiceCollectionExtensions
{
    /// <summary>Shell route of the scan screen; expects <see cref="ScanTarget.BookIdParameter"/>.</summary>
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
        return $"{Route}?{ScanTarget.BookIdParameter}={bookId:D}";
    }

    /// <summary>Returns the navigation target that inserts new photos at <paramref name="position"/>.</summary>
    public static string GetInsertRoute(Guid bookId, int position)
    {
        return FormattableString.Invariant($"{GetRoute(bookId)}&{ScanTarget.InsertAtParameter}={position}");
    }

    /// <summary>Returns the navigation target that retakes a capture.</summary>
    public static string GetReplaceRoute(Guid bookId, Guid captureId)
    {
        return $"{GetRoute(bookId)}&{ScanTarget.ReplaceParameter}={captureId:D}";
    }
}
