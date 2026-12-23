using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Core.Preparation;
using Bindery.Core.Splitting;
using Bindery.Core.Storage;

namespace Bindery.Pipeline.Preparation;

/// <inheritdoc cref="IPageImageService"/>
internal sealed class PageImageService(
    IPageRepository pages,
    ICaptureRepository captures,
    IPageSplitService splitter,
    IBookFileStore files,
    IPagePreparer preparer) : IPageImageService
{
    public async Task<PreparedPage> PrepareAsync(
        Guid pageId,
        Stream destination,
        PagePreparationOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(destination);

        var page = await pages.GetAsync(pageId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Page), pageId);
        var capture = await captures.GetAsync(page.CaptureId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(ScanCapture), page.CaptureId);
        var splitX = await GetSplitXAsync(page, capture, cancellationToken);
        var imagePath = files.FindFile(capture.BookId, BookFileKind.Capture, capture.Id)
            ?? throw new FileNotFoundException($"The image of capture {capture.Id} is missing.");

        var request = new PagePreparationRequest(imagePath, page.Side, splitX, options ?? PagePreparationOptions.ForRecognition);

        return await preparer.PrepareAsync(request, destination, cancellationToken);
    }

    /// <summary>The split line a half page is cut at; detected first if the capture has none yet.</summary>
    private async Task<double?> GetSplitXAsync(Page page, ScanCapture capture, CancellationToken cancellationToken)
    {
        if (page.Side == PageSide.Single)
        {
            return null;
        }

        var split = await splitter.GetSplitAsync(capture.Id, cancellationToken)
            ?? await splitter.EnsurePagesAsync(capture, cancellationToken)
            ?? throw new InvalidOperationException($"Capture {capture.Id} has no split line for its {page.Side} page.");

        return split.SplitX;
    }
}
