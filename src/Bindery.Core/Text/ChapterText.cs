using Bindery.Core.Models;

namespace Bindery.Core.Text;

/// <summary>
/// One section of the book text: a chapter, or the text before the first chapter.
/// </summary>
/// <param name="ChapterId">The chapter, or <see langword="null"/> for the text before the first chapter.</param>
/// <param name="Title">
/// The chapter's title for the table of contents, or <see langword="null"/> for the text before the first chapter.
/// The printed heading stays the first paragraph of the text.
/// </param>
/// <param name="Paragraphs">The paragraphs of the section in reading order.</param>
/// <param name="Level">
/// Whether the section is a chapter or a part that holds the chapters after it; the text before the first chapter is
/// a chapter.
/// </param>
public sealed record ChapterText(
    Guid? ChapterId,
    string? Title,
    IReadOnlyList<TextParagraph> Paragraphs,
    ChapterLevel Level = ChapterLevel.Chapter);
