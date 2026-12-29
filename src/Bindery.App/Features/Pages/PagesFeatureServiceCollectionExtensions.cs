namespace Bindery.App.Features.Pages;

/// <summary>
/// Registers the page overview and its navigation route.
/// </summary>
public static class PagesFeatureServiceCollectionExtensions
{
    /// <summary>Shell route of the page overview; expects <see cref="PagesViewModel.BookIdParameter"/>.</summary>
    public const string Route = "pages";

    public static IServiceCollection AddPagesFeature(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddTransient<PagesViewModel>();
        services.AddTransient<PagesPage>();
        Routing.RegisterRoute(Route, typeof(PagesPage));

        return services;
    }

    /// <summary>Returns the navigation target that opens the page overview of a book.</summary>
    public static string GetRoute(Guid bookId)
    {
        return $"{Route}?{PagesViewModel.BookIdParameter}={bookId:D}";
    }
}
