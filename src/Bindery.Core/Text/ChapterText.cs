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
public sealed record ChapterText(Guid? ChapterId, string? Title, IReadOnlyList<TextParagraph> Paragraphs);
