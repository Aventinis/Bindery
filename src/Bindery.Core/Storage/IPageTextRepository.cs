using Bindery.Core.Models;

namespace Bindery.Core.Storage;

/// <summary>
/// Stores the text of pages. Each page has at most one text.
/// </summary>
public interface IPageTextRepository
{
    /// <summary>Creates or replaces the text of a page and returns the stored text.</summary>
    /// <exception cref="EntityNotFoundException">The page does not exist.</exception>
    Task<PageText> SaveAsync(
        Guid pageId,
        string text,
        PageTextSource source,
        double? confidence,
        CancellationToken cancellationToken = default);

    /// <summary>Returns the text of a page or <see langword="null"/> if it has none yet.</summary>
    Task<PageText?> GetAsync(Guid pageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the source and confidence of the text of every page of a book that has a text, in reading order
    /// (capture position, then side); empty for an unknown book.
    /// </summary>
    Task<IReadOnlyList<PageTextStatus>> GetStatusesByBookAsync(Guid bookId, CancellationToken cancellationToken = default);
}
