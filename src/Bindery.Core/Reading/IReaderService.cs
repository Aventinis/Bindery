namespace Bindery.Core.Reading;

/// <summary>
/// Opens books for reading and keeps their reading position.
/// </summary>
public interface IReaderService
{
    /// <summary>
    /// Opens the book's e-book, creating it first if it was never exported, with the stored reading position
    /// (kept within the book if the book became shorter). An outdated or improvable e-book is opened as it is and
    /// marked (<see cref="ReaderBook.Ebook"/>); making it again stays the reader's decision.
    /// </summary>
    /// <exception cref="Storage.EntityNotFoundException">The book does not exist.</exception>
    Task<ReaderBook> OpenAsync(Guid bookId, CancellationToken cancellationToken = default);

    /// <summary>Creates the e-book again from the current text and opens it at the stored position.</summary>
    /// <exception cref="Storage.EntityNotFoundException">The book does not exist.</exception>
    Task<ReaderBook> RecreateAsync(Guid bookId, CancellationToken cancellationToken = default);

    /// <summary>Stores where the reader is.</summary>
    Task SavePositionAsync(ReadingPosition position, CancellationToken cancellationToken = default);
}
