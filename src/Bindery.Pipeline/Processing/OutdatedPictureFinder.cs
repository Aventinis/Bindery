using Bindery.Core.Imaging;
using Bindery.Core.Preparation;
using Bindery.Core.Storage;
using Microsoft.Extensions.Logging;

namespace Bindery.Pipeline.Processing;

/// <inheritdoc cref="IOutdatedPictureFinder"/>
/// <remarks>
/// Each page is prepared again into the work file, like for recognition, and searched with its stored layout; no
/// OCR. The state lives in the pages' picture version, so a run that is cut short continues after the next start.
/// </remarks>
internal sealed partial class OutdatedPictureFinder(
    IPagePictureRepository repository,
    IPageLayoutRepository layouts,
    IPageImageService images,
    IPictureRegionFinder finder,
    ProcessingSignal signal,
    PageProcessingOptions options,
    ILogger<OutdatedPictureFinder> logger) : IOutdatedPictureFinder
{
    /// <summary>Pages per batch: each is prepared again, so few, and a new capture never waits long.</summary>
    public const int BatchSize = 2;

    public async Task<bool> FindBatchAsync(CancellationToken cancellationToken = default)
    {
        var outdated = await repository.GetOutdatedAsync(finder.Version, BatchSize, cancellationToken);

        if (outdated.Count == 0)
        {
            return false;
        }

        foreach (var page in outdated)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await FindAsync(page.PageId, cancellationToken);
        }

        foreach (var bookId in outdated.Select(page => page.BookId).Distinct())
        {
            signal.ReportProgress(bookId);
        }

        return true;
    }

    /// <summary>Searches one page again; a page that cannot be searched is marked, so it does not come back.</summary>
    private async Task FindAsync(Guid pageId, CancellationToken cancellationToken)
    {
        var layout = await layouts.GetAsync(pageId, cancellationToken);

        if (layout is null)
        {
            await repository.MarkAsync(pageId, finder.Version, cancellationToken);
            return;
        }

        IReadOnlyList<PictureRegion> regions;

        try
        {
            await using (var output = File.Create(options.WorkFilePath))
            {
                await images.PrepareAsync(pageId, output, options: null, cancellationToken);
            }

            regions = await finder.FindAsync(options.WorkFilePath, layout, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogSearchFailed(exception, pageId);
            await repository.MarkAsync(pageId, finder.Version, cancellationToken);
            return;
        }
        finally
        {
            File.Delete(options.WorkFilePath);
        }

        if (await repository.ReplaceAsync(pageId, regions, finder.Version, cancellationToken))
        {
            LogSearched(pageId, regions.Count, finder.Version);
        }
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Searched page {PageId} again for pictures with rules version {Version}: {Count} found.")]
    private partial void LogSearched(Guid pageId, int count, int version);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Page {PageId} could not be searched for pictures again; it keeps its pictures.")]
    private partial void LogSearchFailed(Exception exception, Guid pageId);
}
