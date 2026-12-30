namespace Bindery.Core.Storage;

/// <summary>
/// The words the user kept as they are in a book, so the check for misread words does not suggest a correction
/// for them again. Deleted with the book.
/// </summary>
public interface IWordDismissalRepository
{
    /// <summary>The kept words of the book.</summary>
    Task<IReadOnlyList<string>> GetByBookAsync(Guid bookId, CancellationToken cancellationToken = default);

    /// <summary>Records that the user keeps <paramref name="word"/> in the book; case is ignored.</summary>
    /// <exception cref="ArgumentException">The word is empty.</exception>
    /// <exception cref="EntityNotFoundException">The book does not exist.</exception>
    Task AddAsync(Guid bookId, string word, CancellationToken cancellationToken = default);
}
