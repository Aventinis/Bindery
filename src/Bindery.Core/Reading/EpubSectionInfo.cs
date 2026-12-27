namespace Bindery.Core.Reading;

/// <summary>
/// One content document of an e-book.
/// </summary>
/// <param name="Index">Position in the reading order.</param>
/// <param name="EntryName">Path of the document inside the e-book file, e.g. <c>OEBPS/section-001.xhtml</c>.</param>
/// <param name="Label">Its entry in the table of contents, if it has one.</param>
/// <param name="FirstParagraph">Number of paragraphs in the sections before it.</param>
/// <param name="ParagraphCount">Paragraphs and headings it holds.</param>
/// <param name="CharactersBefore">Characters of the paragraphs in the sections before it.</param>
/// <param name="CharacterCount">Characters of its paragraphs and headings.</param>
public sealed record EpubSectionInfo(
    int Index,
    string EntryName,
    string? Label,
    int FirstParagraph,
    int ParagraphCount,
    long CharactersBefore,
    int CharacterCount);
