using System.Globalization;
using Bindery.Core.Export;
using Bindery.Core.Models;
using Bindery.Core.Text;

namespace Bindery.Epub.Writing;

/// <summary>A section of the book text with its document in the e-book.</summary>
/// <param name="Id">The manifest id, e.g. <c>section-001</c>.</param>
/// <param name="FileName">The document's name, e.g. <c>section-001.xhtml</c>.</param>
/// <param name="Label">What the table of contents calls it: the chapter title, or the book title for the text before the first chapter.</param>
/// <param name="Text">The section's text.</param>
internal sealed record EpubSection(string Id, string FileName, string Label, ChapterText Text)
{
    /// <summary>The sections of a document; a book without any text still gets one, empty section.</summary>
    public static IReadOnlyList<EpubSection> From(EpubDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        IReadOnlyList<ChapterText> texts = document.Sections.Count > 0
            ? document.Sections
            : [new ChapterText(null, null, [])];

        return texts.Select((text, index) => Create(index, text, document.Title)).ToList();
    }

    /// <summary>Whether the section is a chapter rather than the text before the first chapter.</summary>
    public bool IsChapter => Text.ChapterId is not null;

    /// <summary>Whether the section is a part of the book that holds the chapters after it.</summary>
    public bool IsPart => IsChapter && Text.Level == ChapterLevel.Part;

    private static EpubSection Create(int index, ChapterText text, string bookTitle)
    {
        var id = "section-" + (index + 1).ToString("D3", CultureInfo.InvariantCulture);
        var label = string.IsNullOrWhiteSpace(text.Title) ? bookTitle : text.Title.Trim();

        return new EpubSection(id, id + ".xhtml", XmlText.Clean(label), text);
    }
}
