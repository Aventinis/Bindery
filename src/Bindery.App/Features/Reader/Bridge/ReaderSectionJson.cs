namespace Bindery.App.Features.Reader.Bridge;

/// <summary>One section of the book for the reader page.</summary>
internal sealed record ReaderSectionJson(
    string Entry,
    string? Label,
    int FirstParagraph,
    int ParagraphCount,
    long CharactersBefore,
    int CharacterCount);
