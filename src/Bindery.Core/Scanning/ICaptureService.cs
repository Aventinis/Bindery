using Bindery.Core.Models;

namespace Bindery.Core.Scanning;

/// <summary>
/// Takes photos of a book and stores them as captures with a preview image.
/// </summary>
public interface ICaptureService
{
    /// <summary>
    /// Takes a photo with the scan camera, stores it as the book's last capture and creates its preview
    /// image. The capture is kept even if the preview cannot be created.
    /// </summary>
    /// <exception cref="Storage.EntityNotFoundException">The book does not exist.</exception>
    Task<CaptureThumbnail> CaptureAsync(Guid bookId, CaptureMode mode, CancellationToken cancellationToken = default);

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
