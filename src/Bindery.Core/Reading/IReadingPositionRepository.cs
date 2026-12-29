namespace Bindery.Core.Reading;

/// <summary>
/// Stores the reading position per book; deleting a book deletes its position.
/// </summary>
public interface IReadingPositionRepository
{
    /// <summary>Returns the stored position or <see langword="null"/> if the book was never opened in the reader.</summary>
    Task<ReadingPosition?> GetAsync(Guid bookId, CancellationToken cancellationToken = default);

    /// <summary>Stores the position, replacing the previous one.</summary>
    /// <exception cref="Storage.EntityNotFoundException">The book does not exist.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A value is negative or the progress lies outside 0–1.</exception>
    Task SetAsync(ReadingPosition position, CancellationToken cancellationToken = default);
}
