using Bindery.Core.Text;

namespace Bindery.Text.PostProcessing;

/// <inheritdoc cref="IEditableTextFormatter"/>
/// <remarks>
/// The paragraphs and headings are those of the page on its own (<see cref="ParagraphBuilder"/>), before page
/// numbers and running lines are removed: the text shows what the page shows. A page number is never marked as
/// a heading, even when it is centred on its own.
/// </remarks>
internal sealed class EditableTextFormatter : IEditableTextFormatter
{
    public string Format(PageLines page)
    {
        ArgumentNullException.ThrowIfNull(page);

        var lines = page.Lines.Where(line => !string.IsNullOrWhiteSpace(line.Text)).ToList();

        if (lines.Count == 0)
        {
            return string.Empty;
        }

        var paragraphs = ParagraphBuilder.Build(new PageDraft(page.PageId, lines)).Paragraphs;

        return string.Join(EditableTextFormat.ParagraphSeparator, paragraphs.Select(FormatParagraph));
    }

    private static string FormatParagraph(DraftParagraph paragraph)
    {
        var lines = paragraph.Lines.Select(line => FormatLine(line, paragraph.Kind));

        return string.Join('\n', lines);
    }

    private static string FormatLine(string line, TextParagraphKind kind)
    {
        var isHeading = kind == TextParagraphKind.Heading && !PageNumberPattern.IsPageNumber(line);

        return isHeading ? EditableTextFormat.HeadingMarker + line : line;
    }
}
