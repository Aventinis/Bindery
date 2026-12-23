using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Core.Splitting;
using Bindery.Core.Storage;

namespace Bindery.Pipeline.Splitting;

/// <inheritdoc cref="IPageSplitService"/>
internal sealed class PageSplitService(
    ICaptureRepository captures,
    ICaptureSplitRepository splits,
    IPageRepository pages,
    IBookFileStore files,
    IGutterDetector detector) : IPageSplitService
{
    private static readonly PageSide[] _singleSides = [PageSide.Single];
    private static readonly PageSide[] _doubleSides = [PageSide.Left, PageSide.Right];

    public async Task<CaptureSplit?> EnsurePagesAsync(ScanCapture capture, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(capture);

        var split = capture.Mode == CaptureMode.DoublePage
            ? await splits.GetAsync(capture.Id, cancellationToken) ?? await DetectAndStoreAsync(capture, cancellationToken)
            : null;

        var expectedSides = SidesOf(capture.Mode);
        var existing = await pages.GetByCaptureAsync(capture.Id, cancellationToken);

        if (!existing.Select(page => page.Side).SequenceEqual(expectedSides))
        {
            await pages.SetPagesForCaptureAsync(capture.Id, expectedSides, cancellationToken);
        }

        return split;
    }

    public Task<CaptureSplit?> GetSplitAsync(Guid captureId, CancellationToken cancellationToken = default)
    {
        return splits.GetAsync(captureId, cancellationToken);
    }

    public async Task<CaptureSplit> SetManualSplitAsync(Guid captureId, double splitX, CancellationToken cancellationToken = default)
    {
        if (splitX is not (> 0 and < 1))
        {
            throw new ArgumentOutOfRangeException(nameof(splitX), splitX, "The split position must lie inside the image.");
        }

        var capture = await GetCaptureAsync(captureId, cancellationToken);
        var split = new CaptureSplit(capture.Id, splitX, SplitSource.Manual, Confidence: null);

        await StoreAndResetPagesAsync(capture, split, cancellationToken);

        return split;
    }

    public async Task<CaptureSplit> RedetectAsync(Guid captureId, CancellationToken cancellationToken = default)
    {
        var capture = await GetCaptureAsync(captureId, cancellationToken);
        var split = await DetectAsync(capture, cancellationToken);

        await StoreAndResetPagesAsync(capture, split, cancellationToken);

        return split;
    }

    private async Task<ScanCapture> GetCaptureAsync(Guid captureId, CancellationToken cancellationToken)
    {
        return await captures.GetAsync(captureId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(ScanCapture), captureId);
    }

    private async Task<CaptureSplit> DetectAndStoreAsync(ScanCapture capture, CancellationToken cancellationToken)
    {
        var split = await DetectAsync(capture, cancellationToken);
        await splits.SetAsync(split, cancellationToken);

        return split;
    }

    private async Task<CaptureSplit> DetectAsync(ScanCapture capture, CancellationToken cancellationToken)
    {
        var imagePath = files.FindFile(capture.BookId, BookFileKind.Capture, capture.Id)
            ?? throw new FileNotFoundException($"The image of capture {capture.Id} is missing.");
        var detection = await detector.DetectAsync(imagePath, cancellationToken);

        return new CaptureSplit(capture.Id, detection.SplitX, SplitSource.Detected, detection.Confidence);
    }

    /// <summary>
    /// Stores a changed split line. The pages of a double-page capture keep their ids but are cut anew, so
    /// they are marked for processing again.
    /// </summary>
    private async Task StoreAndResetPagesAsync(ScanCapture capture, CaptureSplit split, CancellationToken cancellationToken)
    {
        await splits.SetAsync(split, cancellationToken);

        if (capture.Mode == CaptureMode.DoublePage)
        {
            await pages.SetPagesForCaptureAsync(capture.Id, _doubleSides, cancellationToken);
        }
    }

    private static PageSide[] SidesOf(CaptureMode mode)
    {
        return mode == CaptureMode.DoublePage ? _doubleSides : _singleSides;
    }
}
