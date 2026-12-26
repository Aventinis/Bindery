namespace Bindery.Core.Text;

/// <summary>
/// Composes the running text of a stored book: every page that is book text, in reading order, from the text
/// the user edited or else from the recognized layout. Loads one page at a time.
/// </summary>
public interface IBookTextService
{
    /// <summary>
    /// Returns the text of the book; pages that are not processed yet are missing from it.
    /// </summary>
    Task<BookText> ComposeAsync(Guid bookId, CancellationToken cancellationToken = default);
}
