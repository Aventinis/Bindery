namespace Bindery.App.Features.Export;

/// <summary>
/// Registers the export screen and its navigation route.
/// </summary>
public static class ExportFeatureServiceCollectionExtensions
{
    /// <summary>Shell route of the export screen; expects <see cref="ExportViewModel.BookIdParameter"/>.</summary>
    public const string Route = "export";

    public static IServiceCollection AddExportFeature(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddTransient<ExportViewModel>();
        services.AddTransient<ExportPage>();
        Routing.RegisterRoute(Route, typeof(ExportPage));

        return services;
    }

    /// <summary>Returns the navigation target that opens the export of a book.</summary>
    public static string GetRoute(Guid bookId)
    {
        return $"{Route}?{ExportViewModel.BookIdParameter}={bookId:D}";
    }
}
