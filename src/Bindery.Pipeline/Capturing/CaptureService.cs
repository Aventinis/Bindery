using System.Diagnostics;
using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Core.Scanning;
using Bindery.Core.Splitting;
using Bindery.Core.Storage;
using Bindery.Pipeline.Processing;
using Microsoft.Extensions.Logging;

namespace Bindery.Pipeline.Capturing;

/// <inheritdoc cref="ICaptureService"/>
internal sealed partial class CaptureService(
    IScanCamera camera,
    ICaptureRepository captures,
    IBookFileStore files,
    IThumbnailRenderer thumbnails,
    IPageSplitService splitter,
    IPageDecisionTransfer decisions,
    ProcessingSignal signal,
    ILogger<CaptureService> logger) : ICaptureService
{
    /// <summary>Longer edge of preview images in pixels.</summary>
    public const int ThumbnailMaxEdge = 400;

    /// <summary>Prefix of the staging files the camera writes into the temporary directory.</summary>
    public const string StagingFilePrefix = "bindery-capture-";

    private const string ThumbnailExtension = ".jpg";
    private const int FileBufferSize = 81920;

    private bool _staleStagingFilesRemoved;

    public Task<CaptureThumbnail> CaptureAsync(Guid bookId, CaptureMode mode, CancellationToken cancellationToken = default)
    {
        return TakeAndStoreAsync(StoreAppended, SplitTiming.Later, cancellationToken);

        Task<ScanCapture> StoreAppended(Stream image)
        {
            return captures.AppendAsync(bookId, mode, image, cancellationToken);
        }
    }

    public Task<CaptureThumbnail> InsertCaptureAsync(
        Guid bookId,
        int position,
        CaptureMode mode,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(position);

        return TakeAndStoreAsync(StoreInserted, SplitTiming.Later, cancellationToken);

        Task<ScanCapture> StoreInserted(Stream image)
        {
            return captures.InsertAsync(bookId, position, mode, image, cancellationToken);
        }
    }

    public async Task<CaptureThumbnail> ReplaceCaptureAsync(Guid captureId, CaptureMode mode, CancellationToken cancellationToken = default)
    {
        var old = await captures.GetAsync(captureId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(ScanCapture), captureId);

        // The new photo takes the old position (the old capture moves back by one) before the old one is
        // deleted, so no moment exists without a photo of this page. The user's chapters, cover and roles move
        // to the new pages first.
        var decided = await decisions.ReadAsync(old, cancellationToken);
        // Split at once: the decisions move to the new pages, which must exist for that.
        var replacement = await TakeAndStoreAsync(StoreAtOldPosition, SplitTiming.Now, cancellationToken);
        await decisions.ApplyAsync(decided, replacement.Capture.Id, CancellationToken.None);
        await captures.DeleteAsync(old.Id, CancellationToken.None);

        return replacement with { Capture = replacement.Capture with { Position = old.Position } };

        Task<ScanCapture> StoreAtOldPosition(Stream image)
        {
            return captures.InsertAsync(old.BookId, old.Position, mode, image, cancellationToken);
        }
    }

    public async Task SetModeAsync(Guid captureId, CaptureMode mode, CancellationToken cancellationToken = default)
    {
        var old = await captures.GetAsync(captureId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(ScanCapture), captureId);

        // Changing the mode deletes the pages; the user's chapters, cover and roles go to the new ones.
        var decided = old.Mode == mode ? null : await decisions.ReadAsync(old, cancellationToken);
        await captures.SetModeAsync(captureId, mode, cancellationToken);

        var capture = await captures.GetAsync(captureId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(ScanCapture), captureId);

        await SplitAsync(capture, cancellationToken);

        if (decided is not null)
        {
            await decisions.ApplyAsync(decided, captureId, CancellationToken.None);
        }
    }

    public async Task<IReadOnlyList<CaptureThumbnail>> GetCapturesAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        var all = await captures.GetByBookAsync(bookId, cancellationToken);
        var previews = files.GetFiles(bookId, BookFileKind.Thumbnail);

        return [.. all.Select(capture => new CaptureThumbnail(capture, previews.GetValueOrDefault(capture.Id)))];
    }

    public async Task<ScanSummary> GetSummaryAsync(Guid bookId, int recentCount, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(recentCount);

        var all = await captures.GetByBookAsync(bookId, cancellationToken);
        var recent = new List<CaptureThumbnail>(Math.Min(recentCount, all.Count));

        foreach (var capture in all.TakeLast(recentCount))
        {
            var thumbnailPath = await EnsureThumbnailAsync(capture, cancellationToken);
            recent.Add(new CaptureThumbnail(capture, thumbnailPath));
        }

        return new ScanSummary(all.Count, all.Sum(CountPages), recent);
    }

    public async Task<bool> DeleteLastCaptureAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        var all = await captures.GetByBookAsync(bookId, cancellationToken);

        if (all.Count == 0)
        {
            return false;
        }

        return await captures.DeleteAsync(all[^1].Id, cancellationToken);
    }

    /// <summary>
    /// Returns the preview of a capture, creating it if it is missing. A failure only costs the preview,
    /// never the capture; the next call tries again.
    /// </summary>
    public async Task<string?> EnsureThumbnailAsync(ScanCapture capture, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(capture);

        var existing = files.FindFile(capture.BookId, BookFileKind.Thumbnail, capture.Id);

        if (existing is not null)
        {
            return existing;
        }

        var source = files.FindFile(capture.BookId, BookFileKind.Capture, capture.Id);

        if (source is null)
        {
            LogImageMissing(capture.Id);
            return null;
        }

        try
        {
            using var thumbnail = new MemoryStream();
            await thumbnails.RenderAsync(source, thumbnail, ThumbnailMaxEdge, cancellationToken);
            thumbnail.Position = 0;

            return await files.WriteFileAsync(
                capture.BookId,
                BookFileKind.Thumbnail,
                capture.Id,
                ThumbnailExtension,
                thumbnail,
                cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogThumbnailFailed(exception, capture.Id);
            return null;
        }
    }

    /// <summary>
    /// Lets the camera write a photo to a staging file, stores it with <paramref name="store"/> and creates its preview,
    /// so the shutter is free again. The pages are created at once only when <paramref name="split"/> asks for it;
    /// otherwise the processing worker splits the capture (it splits captures without pages, also after an app kill).
    /// The staging file is always removed.
    /// </summary>
    private async Task<CaptureThumbnail> TakeAndStoreAsync(
        Func<Stream, Task<ScanCapture>> store,
        SplitTiming split,
        CancellationToken cancellationToken)
    {
        RemoveStaleStagingFiles();

        var stagingPath = Path.Combine(Path.GetTempPath(), $"{StagingFilePrefix}{Guid.NewGuid():N}.jpg");

        try
        {
            var started = Stopwatch.GetTimestamp();
            await camera.CaptureToFileAsync(stagingPath, cancellationToken);
            var taken = Stopwatch.GetTimestamp();
            var capture = await StoreAsync(stagingPath, store);
            var stored = Stopwatch.GetTimestamp();
            var thumbnailPath = await EnsureThumbnailAsync(capture, cancellationToken);
            var previewed = Stopwatch.GetTimestamp();

            if (split == SplitTiming.Now)
            {
                await SplitAsync(capture, cancellationToken);
            }
            else
            {
                signal.Wake();
            }

            LogStored(
                capture.Id,
                Milliseconds(started, taken),
                Milliseconds(taken, stored),
                Milliseconds(stored, previewed),
                split == SplitTiming.Now ? $"{Milliseconds(previewed, Stopwatch.GetTimestamp())} ms" : "left to the worker");

            return new CaptureThumbnail(capture, thumbnailPath);
        }
        finally
        {
            File.Delete(stagingPath);
        }
    }

    /// <summary>
    /// Splits a capture into its pages and wakes the processing worker. A failure only delays the split, never
    /// loses the capture: the worker splits captures without pages again.
    /// </summary>
    private async Task SplitAsync(ScanCapture capture, CancellationToken cancellationToken)
    {
        try
        {
            await splitter.EnsurePagesAsync(capture, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogSplitFailed(exception, capture.Id);
        }
        finally
        {
            signal.Wake();
        }
    }

    private static async Task<ScanCapture> StoreAsync(string stagingPath, Func<Stream, Task<ScanCapture>> store)
    {
        await using var image = new FileStream(
            stagingPath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            FileBufferSize,
            FileOptions.Asynchronous | FileOptions.SequentialScan);

        return await store(image);
    }

    /// <summary>
    /// Photos are taken one at a time, so staging files that exist before this service's first photo were
    /// left by a process that was killed while taking one.
    /// </summary>
    private void RemoveStaleStagingFiles()
    {
        if (_staleStagingFilesRemoved)
        {
            return;
        }

        _staleStagingFilesRemoved = true;

        foreach (var path in Directory.EnumerateFiles(Path.GetTempPath(), StagingFilePrefix + "*"))
        {
            try
            {
                File.Delete(path);
            }
            catch (IOException exception)
            {
                LogStagingCleanupFailed(exception, path);
            }
        }
    }

    private static long Milliseconds(long from, long to)
    {
        return (long)Stopwatch.GetElapsedTime(from, to).TotalMilliseconds;
    }

    private static int CountPages(ScanCapture capture)
    {
        return capture.Mode == CaptureMode.DoublePage ? 2 : 1;
    }

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "Capture {CaptureId} stored: camera {CameraMs} ms, storing {StoreMs} ms, preview {PreviewMs} ms, split {Split}.")]
    private partial void LogStored(Guid captureId, long cameraMs, long storeMs, long previewMs, string split);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The image of capture {CaptureId} is missing.")]
    private partial void LogImageMissing(Guid captureId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Creating the preview of capture {CaptureId} failed.")]
    private partial void LogThumbnailFailed(Exception exception, Guid captureId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Splitting capture {CaptureId} into pages failed.")]
    private partial void LogSplitFailed(Exception exception, Guid captureId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Removing the stale staging file {Path} failed.")]
    private partial void LogStagingCleanupFailed(Exception exception, string path);
}
