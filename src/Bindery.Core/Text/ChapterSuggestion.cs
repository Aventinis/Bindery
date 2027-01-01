using Bindery.Core.Models;

namespace Bindery.Core.Text;

/// <summary>
/// A chapter start suggested from the book text.
/// </summary>
/// <param name="PageId">The page the chapter starts on.</param>
/// <param name="Paragraph">Which of the paragraphs that begin on the page opens the chapter, counted from 0.</param>
/// <param name="Title">The suggested title, taken from the heading.</param>
/// <param name="Level">Whether the heading opens a chapter or a part of the book.</param>
public sealed record ChapterSuggestion(
    Guid PageId,
    int Paragraph,
    string Title,
    ChapterLevel Level = ChapterLevel.Chapter);
