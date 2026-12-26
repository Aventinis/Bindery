namespace Bindery.Core.Text;

/// <summary>
/// Provides the content of a stored book for its export: metadata, cover page and the text divided into chapters,
/// with the chapter suggestions brought up to date.
/// </summary>
public interface IBookContentService
{
    /// <summary>Returns the content of the book; pages that are not processed yet are missing from its text.</summary>
    /// <exception cref="Storage.EntityNotFoundException">The book does not exist.</exception>
    Task<BookContent> ComposeAsync(Guid bookId, CancellationToken cancellationToken = default);
}
