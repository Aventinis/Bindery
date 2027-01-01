using System.Diagnostics;
using System.Globalization;
using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Core.Scanning;
using Bindery.Core.Storage;
using Microsoft.Extensions.Logging;

namespace Bindery.Pipeline.Capturing;

/// <inheritdoc cref="ICaptureSharpnessCheck"/>
/// <remarks>
/// A failure only costs the hint: it is logged and the capture counts as not measured.
/// </remarks>
internal sealed partial class CaptureSharpnessCheck(
    IBookFileStore files,
    ICaptureSplitRepository splits,
    ISharpnessMeter meter,
    ILogger<CaptureSharpnessCheck> logger) : ICaptureSharpnessCheck
{
    /// <summary>Where a double page without a split line yet is measured apart.</summary>
    private const double DefaultSplitX = 0.5;

    public async Task<CaptureSharpness> CheckAsync(ScanCapture capture, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(capture);

        var path = files.FindFile(capture.BookId, BookFileKind.Capture, capture.Id);

        if (path is null)
        {
            LogImageMissing(capture.Id);
            return new CaptureSharpness(capture.Id, []);
        }

        try
        {
            var started = Stopwatch.GetTimestamp();
            var sides = await SidesOfAsync(capture, cancellationToken);
            var measured = await meter.MeasureAsync(path, [.. sides.Select(side => side.Part)], cancellationToken);
            var result = new CaptureSharpness(
                capture.Id,
                [.. sides.Zip(measured, (side, sharpness) => new PageSharpness(side.Side, sharpness))]);

            var milliseconds = (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            LogChecked(capture.Id, FormatWidths(measured), result.IsBlurry, milliseconds);

            return result;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogCheckFailed(exception, capture.Id);
            return new CaptureSharpness(capture.Id, []);
        }
    }

    private async Task<IReadOnlyList<SidePart>> SidesOfAsync(ScanCapture capture, CancellationToken cancellationToken)
    {
        if (capture.Mode != CaptureMode.DoublePage)
        {
            return [new SidePart(PageSide.Single, HorizontalRange.Whole)];
        }

        var split = await splits.GetAsync(capture.Id, cancellationToken);
        var splitX = split?.SplitX ?? DefaultSplitX;

        return
        [
            new SidePart(PageSide.Left, new HorizontalRange(0, splitX)),
            new SidePart(PageSide.Right, new HorizontalRange(splitX, 1)),
        ];
    }

    private static string FormatWidths(IReadOnlyList<PartSharpness> measured)
    {
        return string.Join(' ', measured.Select(FormatWidth));
    }

    private static string FormatWidth(PartSharpness part)
    {
        return part.EdgeWidth?.ToString("0.00", CultureInfo.InvariantCulture) ?? "-";
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Sharpness of capture {CaptureId}: edge widths {EdgeWidths}, blurry {IsBlurry}, {Milliseconds} ms.")]
    private partial void LogChecked(Guid captureId, string edgeWidths, bool isBlurry, long milliseconds);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The image of capture {CaptureId} is missing; its sharpness is not checked.")]
    private partial void LogImageMissing(Guid captureId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Checking the sharpness of capture {CaptureId} failed.")]
    private partial void LogCheckFailed(Exception exception, Guid captureId);

    private sealed record SidePart(PageSide Side, HorizontalRange Part);
}
