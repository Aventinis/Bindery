using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Core.Scanning;
using Bindery.Core.Storage;
using Microsoft.Extensions.Logging;

namespace Bindery.Pipeline.Capturing;

/// <inheritdoc cref="ICaptureService"/>
internal sealed partial class CaptureService(
    IScanCamera camera,
    ICaptureRepository captures,
    IBookFileStore files,
    IThumbnailRenderer thumbnails,
    ILogger<CaptureService> logger) : ICaptureService
{
    /// <summary>Longer edge of preview images in pixels.</summary>
    public const int ThumbnailMaxEdge = 400;

    private const string ThumbnailExtension = ".jpg";
    private const int FileBufferSize = 81920;

    public async Task<CaptureThumbnail> CaptureAsync(Guid bookId, CaptureMode mode, CancellationToken cancellationToken = default)
    {
        // The camera writes the photo to a staging file; the repository then streams it into the book.
        var stagingPath = Path.Combine(Path.GetTempPath(), $"bindery-capture-{Guid.NewGuid():N}.jpg");

        try
        {
            await camera.CaptureToFileAsync(stagingPath, cancellationToken);
            var capture = await StoreAsync(bookId, mode, stagingPath, cancellationToken);
            var thumbnailPath = await EnsureThumbnailAsync(capture, cancellationToken);

            return new CaptureThumbnail(capture, thumbnailPath);
        }
        finally
        {
            File.Delete(stagingPath);
        }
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

    private async Task<ScanCapture> StoreAsync(Guid bookId, CaptureMode mode, string stagingPath, CancellationToken cancellationToken)
    {
        await using var image = new FileStream(
            stagingPath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            FileBufferSize,
            FileOptions.Asynchronous | FileOptions.SequentialScan);

        return await captures.AppendAsync(bookId, mode, image, cancellationToken);
    }

    /// <summary>
    /// Returns the preview of a capture, creating it if it is missing. A failure only costs the preview,
    /// never the capture; the next call tries again.
    /// </summary>
    private async Task<string?> EnsureThumbnailAsync(ScanCapture capture, CancellationToken cancellationToken)
    {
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

    private static int CountPages(ScanCapture capture)
    {
        return capture.Mode == CaptureMode.DoublePage ? 2 : 1;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The image of capture {CaptureId} is missing.")]
    private partial void LogImageMissing(Guid captureId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Creating the preview of capture {CaptureId} failed.")]
    private partial void LogThumbnailFailed(Exception exception, Guid captureId);
}
