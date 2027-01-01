using Bindery.Core.Imaging;
using Bindery.Core.Processing;
using Microsoft.Extensions.Logging;

namespace Bindery.Pipeline.Processing;

/// <summary>
/// Searches the prepared page for pictures that share it with text (#92), using the recognized layout to tell
/// the text from the print around it. Reuses the image prepared for recognition, so it costs no preparation. A
/// search that fails leaves the page unsearched instead of failing it; the outdated pictures are searched later.
/// </summary>
internal sealed partial class FindPicturesStep(IPictureRegionFinder finder, ILogger<FindPicturesStep> logger) : IPageProcessingStep
{
    public string Name => "pictures";

    public async Task ExecuteAsync(PageProcessingContext context, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);

        var image = context.ImagePath
            ?? throw new InvalidOperationException("No earlier step prepared the image to search for pictures.");
        var layout = context.Recognition
            ?? throw new InvalidOperationException("No earlier step recognized the layout to search for pictures.");

        try
        {
            context.Pictures = await finder.FindAsync(image, layout, cancellationToken);
            context.PictureVersion = finder.Version;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogSearchFailed(exception, context.Page.Id);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Page {PageId} could not be searched for pictures; it is searched again later.")]
    private partial void LogSearchFailed(Exception exception, Guid pageId);
}
