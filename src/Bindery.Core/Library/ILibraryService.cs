namespace Bindery.Core.Library;

/// <summary>
/// The books on the start screen: listing them with their state, renaming and deleting them.
/// </summary>
public interface ILibraryService
{
    /// <summary>Returns all books, most recently changed first.</summary>
    Task<IReadOnlyList<LibraryBook>> GetBooksAsync(CancellationToken cancellationToken = default);

    /// <summary>Gives the book a new title (trimmed) and returns the stored book.</summary>
    /// <exception cref="ArgumentException">The title is empty.</exception>
    /// <exception cref="Storage.EntityNotFoundException">The book does not exist.</exception>
    Task<Models.Book> RenameAsync(Guid bookId, string title, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the book with all its photos, pages, texts, chapters, e-book and previews. Returns
    /// <see langword="false"/> if the book did not exist.
    /// </summary>
    Task<bool> DeleteAsync(Guid bookId, CancellationToken cancellationToken = default);
}
