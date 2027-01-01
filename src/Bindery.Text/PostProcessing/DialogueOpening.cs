using Bindery.Core.Text;

namespace Bindery.Text.PostProcessing;

/// <summary>
/// Restores the opening quotation mark of a dialogue paragraph that the recognition dropped (#50) – ML Kit loses most
/// single opening marks of British typesetting. Only the clear case is repaired: a paragraph that starts a sentence
/// and whose first quotation mark closes spoken words (<c>…,' said Anna</c>, <c>…?'</c>) without any mark opening
/// them, after a paragraph that does not end inside a quotation. The spoken words then start the paragraph. In doubt
/// the paragraph stays as it is; closing marks are never added.
/// </summary>
internal static class DialogueOpening
{
    /// <summary>
    /// Returns the paragraphs with restored opening marks. Paragraphs that start on a page in
    /// <paramref name="checkedPages"/> (text the user edited) and headings are left as they are.
    /// </summary>
    public static IReadOnlyList<TextParagraph> Apply(IReadOnlyList<TextParagraph> paragraphs, IReadOnlySet<Guid> checkedPages)
    {
        ArgumentNullException.ThrowIfNull(paragraphs);
        ArgumentNullException.ThrowIfNull(checkedPages);

        var result = new List<TextParagraph>(paragraphs.Count);
        var previousEndsOpen = false;

        foreach (var paragraph in paragraphs)
        {
            var repaired = paragraph;

            if (!previousEndsOpen && IsRepairable(paragraph, checkedPages) && MissingOpening(paragraph.Text) is { } opening)
            {
                repaired = paragraph with { Text = opening + paragraph.Text };
            }

            result.Add(repaired);
            previousEndsOpen = EndsOpen(repaired.Text);
        }

        return result;
    }

    private static bool IsRepairable(TextParagraph paragraph, IReadOnlySet<Guid> checkedPages)
    {
        return paragraph.Kind == TextParagraphKind.Paragraph
            && !checkedPages.Contains(paragraph.PageId)
            && paragraph.Text.Length > 0
            && char.IsUpper(paragraph.Text[0]);
    }

    /// <summary>
    /// The opening mark the paragraph lacks, if its first quotation mark closes spoken words; otherwise
    /// <see langword="null"/>.
    /// </summary>
    private static char? MissingOpening(string text)
    {
        for (var index = 0; index < text.Length; index++)
        {
            if (QuotationMarks.IsOpeningAt(text, index))
            {
                return null;
            }

            if (QuotationMarks.IsSpeechEndAt(text, index))
            {
                return QuotationMarks.OpeningFor(text[index]);
            }
        }

        return null;
    }

    /// <summary>Whether a quotation is still open at the end of the paragraph.</summary>
    private static bool EndsOpen(string text)
    {
        var open = 0;

        for (var index = 0; index < text.Length; index++)
        {
            if (QuotationMarks.IsOpeningAt(text, index))
            {
                open++;
            }
            else if (open > 0 && QuotationMarks.SurelyClosesAt(text, index))
            {
                open--;
            }
        }

        return open > 0;
    }
}
