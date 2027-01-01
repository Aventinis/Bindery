using System.Text;
using Bindery.Core.Text;

namespace Bindery.Text.PostProcessing;

/// <summary>
/// Restores the closing quotation mark the recognition dropped before a speech tag (#87): a quotation opened in the
/// paragraph is still open when a <see cref="SpeechTag"/> follows (<c>»Komm her, sagte er.</c>), so the spoken words
/// end right before the tag (<c>»Komm her«, sagte er.</c>). Where the mark goes follows the opening mark
/// (<see cref="QuotationStyle.ClosingPosition"/>). A quotation that is closed later – before another one opens – is
/// left alone: the tag is then part of the spoken words, as in a speaker who quotes someone else.
/// </summary>
internal static class DialogueClosing
{
    /// <summary>
    /// Returns the paragraphs with restored closing marks. Paragraphs that start on a page in
    /// <paramref name="checkedPages"/> (text the user edited) and headings are left as they are.
    /// </summary>
    public static IReadOnlyList<TextParagraph> Apply(IReadOnlyList<TextParagraph> paragraphs, IReadOnlySet<Guid> checkedPages)
    {
        ArgumentNullException.ThrowIfNull(paragraphs);
        ArgumentNullException.ThrowIfNull(checkedPages);

        return [.. paragraphs.Select(paragraph => Repair(paragraph, checkedPages))];
    }

    private static TextParagraph Repair(TextParagraph paragraph, IReadOnlySet<Guid> checkedPages)
    {
        if (paragraph.Kind != TextParagraphKind.Paragraph || checkedPages.Contains(paragraph.PageId))
        {
            return paragraph;
        }

        var closings = MissingClosings(paragraph.Text);

        return closings.Count == 0 ? paragraph : paragraph with { Text = Insert(paragraph.Text, closings) };
    }

    /// <summary>The closing marks the text lacks before its speech tags, in text order.</summary>
    private static List<(int Position, char Mark)> MissingClosings(string text)
    {
        var closings = new List<(int Position, char Mark)>();
        var opening = -1;

        for (var index = 0; index < text.Length; index++)
        {
            if (QuotationMarks.IsOpeningAt(text, index))
            {
                opening = index;
                continue;
            }

            if (opening < 0)
            {
                continue;
            }

            if (QuotationMarks.SurelyClosesAt(text, index))
            {
                opening = -1;
                continue;
            }

            if (SpeechTag.At(text, index) is not { } tag)
            {
                continue;
            }

            if (!IsClosedAfter(text, tag.End))
            {
                var mark = text[opening];

                closings.Add((QuotationStyle.ClosingPosition(tag, mark), QuotationMarks.ClosingFor(mark)));
            }

            opening = -1;
        }

        return closings;
    }

    /// <summary>Whether the open quotation is closed after <paramref name="start"/>, before another one opens.</summary>
    private static bool IsClosedAfter(string text, int start)
    {
        for (var index = start; index < text.Length; index++)
        {
            if (QuotationMarks.IsOpeningAt(text, index))
            {
                return false;
            }

            if (QuotationMarks.SurelyClosesAt(text, index))
            {
                return true;
            }
        }

        return false;
    }

    private static string Insert(string text, List<(int Position, char Mark)> closings)
    {
        var builder = new StringBuilder(text.Length + closings.Count);
        var copied = 0;

        foreach (var (position, mark) in closings)
        {
            builder.Append(text, copied, position - copied).Append(mark);
            copied = position;
        }

        return builder.Append(text, copied, text.Length - copied).ToString();
    }
}
