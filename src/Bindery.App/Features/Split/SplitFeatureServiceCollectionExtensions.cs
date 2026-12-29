namespace Bindery.App.Features.Split;

/// <summary>
/// Registers the split line editor and its navigation route.
/// </summary>
public static class SplitFeatureServiceCollectionExtensions
{
    /// <summary>
    /// Shell route of the split line editor; expects <see cref="SplitViewModel.BookIdParameter"/> and
    /// <see cref="SplitViewModel.CaptureIdParameter"/>.
    /// </summary>
    public const string Route = "split";

    public static IServiceCollection AddSplitFeature(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddTransient<SplitViewModel>();
        services.AddTransient<SplitPage>();
        Routing.RegisterRoute(Route, typeof(SplitPage));

        return services;
    }

    /// <summary>Returns the navigation target that edits the split line of a double-page capture.</summary>
    public static string GetRoute(Guid bookId, Guid captureId)
    {
        return $"{Route}?{SplitViewModel.BookIdParameter}={bookId:D}&{SplitViewModel.CaptureIdParameter}={captureId:D}";
    }
}
