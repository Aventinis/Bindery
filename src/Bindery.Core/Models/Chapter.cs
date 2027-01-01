namespace Bindery.Core.Models;

/// <summary>
/// A chapter of a book. It starts at a paragraph of a page; chapters are ordered by the reading order of their
/// start pages, then by that paragraph.
/// </summary>
/// <param name="Id">Unique identifier.</param>
/// <param name="BookId">The book this chapter belongs to.</param>
/// <param name="Title">Chapter title shown in the table of contents.</param>
/// <param name="StartPageId">The page the chapter starts on.</param>
/// <param name="StartParagraph">
/// Which of the paragraphs that begin on the start page opens the chapter, counted from 0; a paragraph carried
/// over from the previous page does not count. At most one chapter starts at a paragraph.
/// </param>
/// <param name="Source">Whether the chapter was suggested from the text or chosen by the user.</param>
/// <param name="Level">Whether it is a chapter or a part that holds the chapters after it.</param>
public sealed record Chapter(
    Guid Id,
    Guid BookId,
    string Title,
    Guid StartPageId,
    int StartParagraph,
    ChapterSource Source,
    ChapterLevel Level = ChapterLevel.Chapter);
