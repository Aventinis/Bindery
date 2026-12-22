using Bindery.Core.Models;

namespace Bindery.Core.Storage;

/// <summary>
/// Stores the chapters of books. A chapter is deleted together with its start page.
/// </summary>
public interface IChapterRepository
{
    /// <summary>Starts a new chapter on <paramref name="startPageId"/>.</summary>
    /// <exception cref="EntityNotFoundException">The page does not exist.</exception>
    /// <exception cref="InvalidOperationException">A chapter already starts on this page.</exception>
    Task<Chapter> AddAsync(Guid startPageId, string title, CancellationToken cancellationToken = default);

    /// <summary>Returns the chapters of a book in reading order of their start pages.</summary>
    Task<IReadOnlyList<Chapter>> GetByBookAsync(Guid bookId, CancellationToken cancellationToken = default);

    /// <summary>Changes the title of a chapter and returns the stored chapter.</summary>
    /// <exception cref="EntityNotFoundException">The chapter does not exist.</exception>
    Task<Chapter> RenameAsync(Guid chapterId, string title, CancellationToken cancellationToken = default);

    /// <summary>Deletes a chapter. Returns <see langword="false"/> if it did not exist.</summary>
    Task<bool> DeleteAsync(Guid chapterId, CancellationToken cancellationToken = default);
}
