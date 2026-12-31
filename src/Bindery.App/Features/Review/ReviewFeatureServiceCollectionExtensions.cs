namespace Bindery.App.Features.Review;

/// <summary>
/// Registers the text review screen and its navigation route.
/// </summary>
public static class ReviewFeatureServiceCollectionExtensions
{
    /// <summary>
    /// Shell route of the review screen; expects <see cref="ReviewViewModel.BookIdParameter"/> and optionally
    /// <see cref="ReviewViewModel.PageIdParameter"/>.
    /// </summary>
    public const string Route = "review";

    public static IServiceCollection AddReviewFeature(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddTransient<ReviewImageCache>();
        services.AddTransient<ReviewWordSuggestions>();
        services.AddTransient<ReviewWordMarks>();
        services.AddTransient<ReviewViewModel>();
        services.AddTransient<ReviewPage>();
        Routing.RegisterRoute(Route, typeof(ReviewPage));

        return services;
    }

    /// <summary>Returns the navigation target that opens the review of a book at <paramref name="pageId"/>.</summary>
    public static string GetRoute(Guid bookId, Guid pageId)
    {
        return $"{Route}?{ReviewViewModel.BookIdParameter}={bookId:D}&{ReviewViewModel.PageIdParameter}={pageId:D}";
    }
}
