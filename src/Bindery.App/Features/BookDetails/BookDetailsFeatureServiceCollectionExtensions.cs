namespace Bindery.App.Features.BookDetails;

/// <summary>
/// Registers the book details screen and its navigation route.
/// </summary>
public static class BookDetailsFeatureServiceCollectionExtensions
{
    /// <summary>Shell route of the book details; expects <see cref="BookDetailsViewModel.BookIdParameter"/>.</summary>
    public const string Route = "book-details";

    public static IServiceCollection AddBookDetailsFeature(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddTransient<BookDetailsViewModel>();
        services.AddTransient<BookDetailsPage>();
        Routing.RegisterRoute(Route, typeof(BookDetailsPage));

        return services;
    }

    /// <summary>Returns the navigation target that opens the details of a book.</summary>
    public static string GetRoute(Guid bookId)
    {
        return $"{Route}?{BookDetailsViewModel.BookIdParameter}={bookId:D}";
    }
}
