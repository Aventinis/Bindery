using Bindery.Core.Text;

namespace Bindery.Text.PostProcessing;

/// <summary>
/// Restores both quotation marks of spoken words the recognition dropped entirely (#87): a paragraph without any
/// quotation mark that starts with a capital letter and whose first sentence ends in a <see cref="SpeechTag"/>
/// (<c>Komm her, sagte er.</c>) is dialogue. The spoken words get the book's own marks
/// (<see cref="QuotationStyle.Of"/>): <c>»Komm her«, sagte er.</c> The form is kept strict, because narration has the
/// same shape (<c>Als er kam, sagte er nichts.</c>): the speaker must end the tag's clause, and a tag that introduces
/// reported speech (<c>fragte er, ob …</c>) does not count. A book whose style is unknown and a paragraph that
/// continues a quotation of the previous one are left alone.
/// </summary>
internal static class DialogueWithoutMarks
{
    private const string ClauseEnd = ".,;:!?";

    /// <summary>
    /// Returns the paragraphs with restored marks. Paragraphs that start on a page in <paramref name="checkedPages"/>
    /// (text the user edited) and headings are left as they are.
    /// </summary>
    public static IReadOnlyList<TextParagraph> Apply(IReadOnlyList<TextParagraph> paragraphs, IReadOnlySet<Guid> checkedPages)
    {
        ArgumentNullException.ThrowIfNull(paragraphs);
        ArgumentNullException.ThrowIfNull(checkedPages);

        var style = QuotationStyle.Of(paragraphs
            .Where(paragraph => paragraph.Kind == TextParagraphKind.Paragraph)
            .Select(paragraph => paragraph.Text));

        if (style is not { } opening)
        {
            return paragraphs;
        }

        var result = new List<TextParagraph>(paragraphs.Count);
        var previousEndsOpen = false;

        foreach (var paragraph in paragraphs)
        {
            var repaired = paragraph;

            if (!previousEndsOpen && IsRepairable(paragraph, checkedPages) && FirstSentenceTag(paragraph.Text) is { } tag)
            {
                repaired = paragraph with { Text = Mark(paragraph.Text, tag, opening) };
            }

            result.Add(repaired);
            previousEndsOpen = QuotationMarks.EndsOpen(repaired.Text);
        }

        return result;
    }

    private static bool IsRepairable(TextParagraph paragraph, IReadOnlySet<Guid> checkedPages)
    {
        return paragraph.Kind == TextParagraphKind.Paragraph
            && !checkedPages.Contains(paragraph.PageId)
            && paragraph.Text.Length > 0
            && char.IsUpper(paragraph.Text[0])
            && !HasMarks(paragraph.Text);
    }

    private static bool HasMarks(string text)
    {
        for (var index = 0; index < text.Length; index++)
        {
            if (QuotationMarks.IsOpeningAt(text, index) || QuotationMarks.IsClosingAt(text, index))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The speech tag that ends the first sentence, if it has the strict form of a tag.</summary>
    private static SpeechTag? FirstSentenceTag(string text)
    {
        for (var index = 0; index < text.Length; index++)
        {
            if (SpeechTag.At(text, index) is { } tag)
            {
                return IsStrict(text, tag) ? tag : null;
            }

            if (EndsSentenceAt(text, index))
            {
                return null;
            }
        }

        return null;
    }

    private static bool EndsSentenceAt(string text, int index)
    {
        return text[index] switch
        {
            '?' or '!' => true,
            '.' or '…' => index + 1 < text.Length && char.IsWhiteSpace(text[index + 1]),
            _ => false,
        };
    }

    /// <summary>
    /// Whether the speaker ends the tag's clause and the tag does not introduce reported speech
    /// (<c>fragte er, ob …</c>).
    /// </summary>
    private static bool IsStrict(string text, SpeechTag tag)
    {
        if (tag.End == text.Length)
        {
            return true;
        }

        if (!ClauseEnd.Contains(text[tag.End], StringComparison.Ordinal))
        {
            return false;
        }

        return text[tag.End] != ',' || !IntroducesReportedSpeech(text, tag.End + 1);
    }

    private static bool IntroducesReportedSpeech(string text, int start)
    {
        var rest = text.AsSpan(start).TrimStart(' ');
        var length = rest.IndexOfAny(" " + ClauseEnd);
        var word = length < 0 ? rest : rest[..length];

        return SpeechTagWords.IndirectSpeech.Contains(word.ToString());
    }

    private static string Mark(string text, SpeechTag tag, char opening)
    {
        var position = QuotationStyle.ClosingPosition(tag, opening);

        return string.Concat(opening.ToString(), text[..position], QuotationMarks.ClosingFor(opening).ToString(), text[position..]);
    }
}
