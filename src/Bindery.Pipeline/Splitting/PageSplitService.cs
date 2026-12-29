using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Core.Splitting;
using Bindery.Core.Storage;
using Bindery.Pipeline.Processing;
using Microsoft.Extensions.Logging;

namespace Bindery.Pipeline.Splitting;

/// <inheritdoc cref="IPageSplitService"/>
internal sealed partial class PageSplitService(
    ICaptureRepository captures,
    ICaptureSplitRepository splits,
    IPageRepository pages,
    IBookFileStore files,
    IGutterDetector detector,
    ProcessingSignal signal,
    TimeProvider timeProvider,
    ILogger<PageSplitService> logger) : IPageSplitService
{
    private static readonly PageSide[] _singleSides = [PageSide.Single];
    private static readonly PageSide[] _doubleSides = [PageSide.Left, PageSide.Right];

    /// <summary>
    /// Scanning and the processing worker may split the same capture at the same time; one change of splits
    /// and pages at a time keeps them from detecting twice or resetting each other's pages.
    /// </summary>
    private readonly SemaphoreSlim _gate = new(1, 1);

    public async Task<CaptureSplit?> EnsurePagesAsync(ScanCapture capture, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(capture);

        await _gate.WaitAsync(cancellationToken);

        try
        {
            return await EnsurePagesLockedAsync(capture, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<CaptureSplit?> EnsurePagesLockedAsync(ScanCapture capture, CancellationToken cancellationToken)
    {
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

        await _gate.WaitAsync(cancellationToken);

        try
        {
            var capture = await GetCaptureAsync(captureId, cancellationToken);
            var split = new CaptureSplit(capture.Id, splitX, SplitSource.Manual, Confidence: null);

            await StoreAndResetPagesAsync(capture, split, cancellationToken);

            return split;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<CaptureSplit> RedetectAsync(Guid captureId, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);

        try
        {
            var capture = await GetCaptureAsync(captureId, cancellationToken);
            var split = await DetectAsync(capture, cancellationToken);

            await StoreAndResetPagesAsync(capture, split, cancellationToken);

            return split;
        }
        finally
        {
            _gate.Release();
        }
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
        var started = timeProvider.GetTimestamp();
        var detection = await detector.DetectAsync(imagePath, cancellationToken);
        var elapsed = timeProvider.GetElapsedTime(started);

        LogDetected(capture.Id, detection.SplitX, detection.Confidence, (long)elapsed.TotalMilliseconds);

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
            signal.Wake();
        }
    }

    private static PageSide[] SidesOf(CaptureMode mode)
    {
        return mode == CaptureMode.DoublePage ? _doubleSides : _singleSides;
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Split of capture {CaptureId} detected at {SplitX:0.000} (confidence {Confidence:0.00}) in {Milliseconds} ms.")]
    private partial void LogDetected(Guid captureId, double splitX, double confidence, long milliseconds);
}
