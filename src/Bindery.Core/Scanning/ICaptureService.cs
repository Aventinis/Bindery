using Bindery.Core.Models;

namespace Bindery.Core.Scanning;

/// <summary>
/// Takes photos of a book and stores them as captures with a preview image. Every new capture is split
/// into its pages right away; if that fails, the capture is kept and split later
/// (<see cref="Splitting.IPageSplitService.EnsurePagesAsync"/>).
/// </summary>
public interface ICaptureService
{
    /// <summary>
    /// Takes a photo with the scan camera, stores it as the book's last capture and creates its preview
    /// image. The capture is kept even if the preview cannot be created. Its pages are created afterwards by the
    /// processing worker, so the next photo does not wait for the gutter detection.
    /// </summary>
    /// <exception cref="Storage.EntityNotFoundException">The book does not exist.</exception>
    Task<CaptureThumbnail> CaptureAsync(Guid bookId, CaptureMode mode, CancellationToken cancellationToken = default);

    /// <summary>
    /// Takes a photo and inserts it at <paramref name="position"/> (0 to the number of captures); later
    /// captures move back by one. Used for pages that were forgotten while scanning. Like
    /// <see cref="CaptureAsync"/>, its pages are created afterwards.
    /// </summary>
    /// <exception cref="Storage.EntityNotFoundException">The book does not exist.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The position is outside the valid range.</exception>
    Task<CaptureThumbnail> InsertCaptureAsync(
        Guid bookId,
        int position,
        CaptureMode mode,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Takes a new photo for an existing capture: the new capture takes its position and the old one is
    /// deleted afterwards, so an interruption leaves both photos rather than none. Its pages are created at once:
    /// the user's chapters, cover and roles move onto them.
    /// </summary>
    /// <exception cref="Storage.EntityNotFoundException">The capture does not exist.</exception>
    Task<CaptureThumbnail> ReplaceCaptureAsync(Guid captureId, CaptureMode mode, CancellationToken cancellationToken = default);

    /// <summary>
    /// Changes whether a capture shows a double or a single page and splits it into pages again. A split
    /// line the capture had before is kept.
    /// </summary>
    /// <exception cref="Storage.EntityNotFoundException">The capture does not exist.</exception>
    Task SetModeAsync(Guid captureId, CaptureMode mode, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns all captures of a book in reading order with the preview images that already exist; use
    /// <see cref="EnsureThumbnailAsync"/> to create missing ones.
    /// </summary>
    Task<IReadOnlyList<CaptureThumbnail>> GetCapturesAsync(Guid bookId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the path of the capture's preview image, creating it if it is missing, or
    /// <see langword="null"/> if it cannot be created.
    /// </summary>
    Task<string?> EnsureThumbnailAsync(ScanCapture capture, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the scan progress of a book with its <paramref name="recentCount"/> latest captures.
    /// Missing preview images are created again.
    /// </summary>
    Task<ScanSummary> GetSummaryAsync(Guid bookId, int recentCount, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the book's last capture with all its files. Returns <see langword="false"/> if the book
    /// has no captures.
    /// </summary>
    Task<bool> DeleteLastCaptureAsync(Guid bookId, CancellationToken cancellationToken = default);
}
