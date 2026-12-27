using Bindery.App.Features.Reader.Settings;

namespace Bindery.App.Features.Reader;

/// <summary>
/// Registers the reader screen and its navigation route.
/// </summary>
public static class ReaderFeatureServiceCollectionExtensions
{
    /// <summary>Shell route of the reader; expects <see cref="ReaderViewModel.BookIdParameter"/>.</summary>
    public const string Route = "reader";

    public static IServiceCollection AddReaderFeature(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddTransient<ReaderSettingsViewModel>();
        services.AddTransient<ReaderViewModel>();
        services.AddTransient<ReaderPage>();
        Routing.RegisterRoute(Route, typeof(ReaderPage));

        return services;
    }

    /// <summary>Returns the navigation target that opens a book in the reader.</summary>
    public static string GetRoute(Guid bookId)
    {
        return $"{Route}?{ReaderViewModel.BookIdParameter}={bookId:D}";
    }
}
