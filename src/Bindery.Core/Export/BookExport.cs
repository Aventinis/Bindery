namespace Bindery.Core.Export;

/// <summary>
/// The e-book made from a book.
/// </summary>
/// <param name="FilePath">Where the e-book is stored.</param>
/// <param name="FileName">The name to show or share it under, from the book's title (e.g. <c>Anna.epub</c>).</param>
/// <param name="ChapterCount">How many chapters the table of contents lists.</param>
/// <param name="ParagraphCount">How many paragraphs and headings the text has; 0 for a book without text yet.</param>
/// <param name="HasCover">Whether the e-book has a cover image.</param>
/// <param name="IllustrationCount">How many pictures of illustration pages the e-book shows.</param>
public sealed record BookExport(
    string FilePath,
    string FileName,
    int ChapterCount,
    int ParagraphCount,
    bool HasCover,
    int IllustrationCount = 0);
