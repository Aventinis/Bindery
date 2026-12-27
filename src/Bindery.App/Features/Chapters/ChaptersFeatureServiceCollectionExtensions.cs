namespace Bindery.App.Features.Chapters;

/// <summary>
/// Registers the chapter screen and its navigation route.
/// </summary>
public static class ChaptersFeatureServiceCollectionExtensions
{
    /// <summary>
    /// Shell route of the chapter screen; expects <see cref="ChaptersViewModel.BookIdParameter"/> and optionally
    /// <see cref="ChaptersViewModel.CaptureIdParameter"/>.
    /// </summary>
    public const string Route = "chapters";

    public static IServiceCollection AddChaptersFeature(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddTransient<ChaptersViewModel>();
        services.AddTransient<ChaptersPage>();
        Routing.RegisterRoute(Route, typeof(ChaptersPage));

        return services;
    }

    /// <summary>Returns the navigation target that opens the chapters of a book.</summary>
    public static string GetRoute(Guid bookId)
    {
        return $"{Route}?{ChaptersViewModel.BookIdParameter}={bookId:D}";
    }

    /// <summary>Returns the navigation target that chooses a chapter start on a capture right away.</summary>
    public static string GetStartRoute(Guid bookId, Guid captureId)
    {
        return $"{GetRoute(bookId)}&{ChaptersViewModel.CaptureIdParameter}={captureId:D}";
    }
}
