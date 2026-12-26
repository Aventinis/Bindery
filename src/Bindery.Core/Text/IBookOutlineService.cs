namespace Bindery.Core.Text;

/// <summary>
/// Composes the text of a stored book, suggests its chapters anew and returns both.
/// </summary>
public interface IBookOutlineService
{
    /// <summary>
    /// Composes the book text, replaces the suggested chapters with new suggestions from it and returns the text
    /// with all chapters.
    /// </summary>
    /// <exception cref="Storage.EntityNotFoundException">The book does not exist.</exception>
    Task<BookOutline> LoadAsync(Guid bookId, CancellationToken cancellationToken = default);
}
