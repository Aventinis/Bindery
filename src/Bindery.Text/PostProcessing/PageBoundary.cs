using Bindery.Core.Text;

namespace Bindery.Text.PostProcessing;

/// <summary>
/// Decides whether the last paragraph of a page runs on to the next page: when the next page starts in lower
/// case – a broken word or sentence goes on, whatever the indentation looks like on a curved page – or when the
/// page does not end the paragraph and the next page does not start a new one. A capital says nothing: German
/// nouns start with one. A heading on either side never runs on.
/// </summary>
internal static class PageBoundary
{
    public static bool Continues(PageParagraphs previous, PageParagraphs next)
    {
        ArgumentNullException.ThrowIfNull(previous);
        ArgumentNullException.ThrowIfNull(next);

        var last = previous.Paragraphs[^1];
        var first = next.Paragraphs[0];

        if (last.Kind != TextParagraphKind.Paragraph || first.Kind != TextParagraphKind.Paragraph)
        {
            return false;
        }

        if (Hyphenation.StartsLowerCase(first.Lines[0]))
        {
            return true;
        }

        return !previous.EndsParagraph && !next.StartsParagraph;
    }
}
