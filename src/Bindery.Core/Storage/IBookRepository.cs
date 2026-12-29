using Bindery.Core.Models;

namespace Bindery.Core.Storage;

/// <summary>
/// Stores books. Deleting a book removes everything belonging to it, including its files.
/// </summary>
public interface IBookRepository
{
    /// <summary>Creates a new book in status <see cref="BookStatus.Scanning"/>.</summary>
    Task<Book> CreateAsync(string title, CancellationToken cancellationToken = default);

    /// <summary>Returns the book or <see langword="null"/> if it does not exist.</summary>
    Task<Book?> GetAsync(Guid bookId, CancellationToken cancellationToken = default);

    /// <summary>Returns all books, most recently updated first.</summary>
    Task<IReadOnlyList<Book>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves title, author, language, status and cover of <paramref name="book"/> and returns the stored
    /// book with an updated <see cref="Book.UpdatedAt"/>.
    /// </summary>
    /// <exception cref="EntityNotFoundException">The book does not exist.</exception>
    /// <exception cref="ArgumentException">The cover page does not belong to the book.</exception>
    Task<Book> UpdateAsync(Book book, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the book with all captures, pages, texts, chapters and files.
    /// Returns <see langword="false"/> if the book did not exist.
    /// </summary>
    Task<bool> DeleteAsync(Guid bookId, CancellationToken cancellationToken = default);
}
