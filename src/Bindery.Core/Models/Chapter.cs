namespace Bindery.Core.Models;

/// <summary>
/// A chapter of a book. Chapters are ordered by the reading order of their start pages.
/// </summary>
/// <param name="Id">Unique identifier.</param>
/// <param name="BookId">The book this chapter belongs to.</param>
/// <param name="Title">Chapter title shown in the table of contents.</param>
/// <param name="StartPageId">The page the chapter starts on; at most one chapter per page.</param>
public sealed record Chapter(
    Guid Id,
    Guid BookId,
    string Title,
    Guid StartPageId);
