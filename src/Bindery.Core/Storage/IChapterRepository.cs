using Bindery.Core.Models;
using Bindery.Core.Text;

namespace Bindery.Core.Storage;

/// <summary>
/// Stores the chapters of books: those the user chose and the current suggestions. A chapter is deleted together
/// with its start page. Deleting a chapter remembers its start, so it is not suggested there again.
/// </summary>
public interface IChapterRepository
{
    /// <summary>
    /// Starts a chapter the user chose at paragraph <paramref name="startParagraph"/> of
    /// <paramref name="startPageId"/>. A suggestion at the same start is replaced; a start the user dismissed
    /// before is allowed again.
    /// </summary>
    /// <param name="startPageId">The page the chapter starts on.</param>
    /// <param name="startParagraph">Which of the paragraphs that begin on the page opens it, counted from 0.</param>
    /// <param name="title">The title for the table of contents.</param>
    /// <param name="level">
    /// Chapter or part; <see langword="null"/> takes the level of a suggestion at the same start, else a chapter.
    /// </param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <exception cref="EntityNotFoundException">The page does not exist.</exception>
    /// <exception cref="InvalidOperationException">A chapter the user chose already starts there.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="startParagraph"/> is negative.</exception>
    Task<Chapter> AddAsync(
        Guid startPageId,
        int startParagraph,
        string title,
        ChapterLevel? level = null,
        CancellationToken cancellationToken = default);

    /// <summary>Returns the chapters of a book in reading order of their starts.</summary>
    Task<IReadOnlyList<Chapter>> GetByBookAsync(Guid bookId, CancellationToken cancellationToken = default);

    /// <summary>Changes the title of a chapter, which makes it the user's, and returns the stored chapter.</summary>
    /// <exception cref="EntityNotFoundException">The chapter does not exist.</exception>
    Task<Chapter> RenameAsync(Guid chapterId, string title, CancellationToken cancellationToken = default);

    /// <summary>
    /// Makes a chapter a part or a chapter, which makes it the user's, and returns the stored chapter.
    /// </summary>
    /// <exception cref="EntityNotFoundException">The chapter does not exist.</exception>
    Task<Chapter> SetLevelAsync(Guid chapterId, ChapterLevel level, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a chapter and remembers its start, so it is not suggested again. Returns <see langword="false"/>
    /// if it did not exist.
    /// </summary>
    Task<bool> DeleteAsync(Guid chapterId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces the suggested chapters of a book with <paramref name="suggestions"/> in one transaction. A
    /// suggestion is left out where a chapter of the user starts, where the user deleted a chapter, or if its page
    /// no longer belongs to the book.
    /// </summary>
    Task ReplaceSuggestionsAsync(
        Guid bookId,
        IReadOnlyList<ChapterSuggestion> suggestions,
        CancellationToken cancellationToken = default);
}
