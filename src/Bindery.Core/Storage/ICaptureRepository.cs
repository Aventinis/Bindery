using Bindery.Core.Models;

namespace Bindery.Core.Storage;

/// <summary>
/// Stores the captures of a book together with their image files. Positions within a book are always
/// contiguous, starting at zero.
/// </summary>
public interface ICaptureRepository
{
    /// <summary>
    /// Stores <paramref name="image"/> (JPEG) and adds the capture after the last one of the book.
    /// The image is streamed to disk, never buffered completely in memory.
    /// </summary>
    /// <exception cref="EntityNotFoundException">The book does not exist.</exception>
    Task<ScanCapture> AppendAsync(
        Guid bookId,
        CaptureMode mode,
        Stream image,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Stores <paramref name="image"/> (JPEG) and inserts the capture at <paramref name="position"/>
    /// (0 to the number of captures); later captures move back by one.
    /// </summary>
    /// <exception cref="EntityNotFoundException">The book does not exist.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The position is outside the valid range.</exception>
    Task<ScanCapture> InsertAsync(
        Guid bookId,
        int position,
        CaptureMode mode,
        Stream image,
        CancellationToken cancellationToken = default);

    /// <summary>Returns the capture or <see langword="null"/> if it does not exist.</summary>
    Task<ScanCapture?> GetAsync(Guid captureId, CancellationToken cancellationToken = default);

    /// <summary>Returns the captures of a book ordered by position.</summary>
    Task<IReadOnlyList<ScanCapture>> GetByBookAsync(Guid bookId, CancellationToken cancellationToken = default);

    /// <summary>Moves a capture to <paramref name="newPosition"/>; captures in between shift by one.</summary>
    /// <exception cref="EntityNotFoundException">The capture does not exist.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The position is outside the valid range.</exception>
    Task MoveAsync(Guid captureId, int newPosition, CancellationToken cancellationToken = default);

    /// <summary>
    /// Puts all captures of a book into the given order in one step, e.g. after drag and drop.
    /// </summary>
    /// <param name="bookId">The book whose captures are reordered.</param>
    /// <param name="captureIds">Every capture of the book exactly once, in the new reading order.</param>
    /// <exception cref="ArgumentException">
    /// The list misses a capture of the book, contains one twice or contains one of another book.
    /// </exception>
    Task ReorderAsync(Guid bookId, IReadOnlyList<Guid> captureIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Changes whether the capture is treated as a double or a single page. If the mode actually changes,
    /// the capture's pages (with their texts, chapters and files) are deleted, because their sides no
    /// longer fit; processing cuts new pages from the capture.
    /// </summary>
    /// <exception cref="EntityNotFoundException">The capture does not exist.</exception>
    Task SetModeAsync(Guid captureId, CaptureMode mode, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the capture, its pages and all their files; later captures move forward by one.
    /// Returns <see langword="false"/> if the capture did not exist.
    /// </summary>
    Task<bool> DeleteAsync(Guid captureId, CancellationToken cancellationToken = default);
}
