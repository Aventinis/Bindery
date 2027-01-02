namespace Bindery.Core.Processing;

/// <summary>
/// The processing state of books for the user interface: progress, retries and which book goes first.
/// </summary>
public interface IBookProcessingService
{
    /// <summary>
    /// Raised after a page of a book was processed or its state changed; the argument is the book's id. Raised
    /// on a background thread.
    /// </summary>
    event EventHandler<Guid>? ProgressChanged;

    /// <summary>
    /// Raised when <see cref="IsWorking"/> changes; raised on a background thread.
    /// </summary>
    event EventHandler? WorkingChanged;

    /// <summary>
    /// Whether the worker is working through pages that wait for recognition, or captures that wait to be split.
    /// It stays set from one book to the next and is cleared once nothing waits or the worker stops; updating
    /// pages that were processed with older rules does not count.
    /// </summary>
    bool IsWorking { get; }

    /// <summary>Counts the book's pages by processing state.</summary>
    Task<BookProcessingProgress> GetProgressAsync(Guid bookId, CancellationToken cancellationToken = default);

    /// <summary>Queues the book's failed pages again and returns how many there were.</summary>
    Task<int> RetryFailedAsync(Guid bookId, CancellationToken cancellationToken = default);

    /// <summary>Processes the pages of <paramref name="bookId"/> before those of other books (not persisted).</summary>
    void Prioritize(Guid bookId);
}
