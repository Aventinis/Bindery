using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Core.Preparation;
using Bindery.Core.Splitting;
using Bindery.Core.Storage;

namespace Bindery.Pipeline.Preparation;

/// <inheritdoc cref="IPageImageService"/>
/// <remarks>
/// Prepares one page – or one picture across a double page (#102) – at a time: the processing worker, the export and a
/// screen that shows a page (the text review) never hold two decoded pages at once; the second waits for the first.
/// </remarks>
internal sealed class PageImageService(
    IPageRepository pages,
    ICaptureRepository captures,
    IPageSplitService splitter,
    IBookFileStore files,
    IPagePreparer preparer,
    ISpreadPictureRenderer spreads) : IPageImageService
{
    private readonly SemaphoreSlim _oneAtATime = new(1, 1);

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

        await _oneAtATime.WaitAsync(cancellationToken);

        try
        {
            return await preparer.PrepareAsync(request, destination, cancellationToken);
        }
        finally
        {
            _oneAtATime.Release();
        }
    }

    public async Task<PixelSize> PrepareSpreadAsync(
        PagePicture left,
        PagePicture right,
        Stream destination,
        PagePreparationOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        ArgumentNullException.ThrowIfNull(destination);

        var leftPage = await pages.GetAsync(left.PageId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Page), left.PageId);
        var rightPage = await pages.GetAsync(right.PageId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Page), right.PageId);

        if (leftPage.Side != PageSide.Left || rightPage.Side != PageSide.Right || leftPage.CaptureId != rightPage.CaptureId)
        {
            throw new ArgumentException("A picture across a double page needs its halves on the left and the right page of one capture.");
        }

        var capture = await captures.GetAsync(leftPage.CaptureId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(ScanCapture), leftPage.CaptureId);
        var splitX = await GetSplitXAsync(leftPage, capture, cancellationToken)
            ?? throw new InvalidOperationException($"Capture {capture.Id} has no split line.");
        var imagePath = files.FindFile(capture.BookId, BookFileKind.Capture, capture.Id)
            ?? throw new FileNotFoundException($"The image of capture {capture.Id} is missing.");

        var request = new SpreadPictureRequest(
            imagePath,
            splitX,
            left.Region,
            right.Region,
            options ?? PagePreparationOptions.ForRecognition);

        await _oneAtATime.WaitAsync(cancellationToken);

        try
        {
            return await spreads.RenderAsync(request, destination, cancellationToken);
        }
        finally
        {
            _oneAtATime.Release();
        }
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
