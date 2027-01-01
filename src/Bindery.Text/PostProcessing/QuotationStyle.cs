namespace Bindery.Text.PostProcessing;

/// <summary>
/// How a book sets its quotations (#87): which opening mark it uses, and where a closing mark stands against the
/// punctuation before a speech tag. German typesetting closes before the comma (<c>»Komm her«, sagte er</c>,
/// <c>»Wirklich?«, fragte er</c>), British and American typesetting after it (<c>'Come here,' she said</c>).
/// </summary>
internal static class QuotationStyle
{
    private const string GermanOpening = "»„›‚";

    /// <summary>The fewest quotation marks a book needs before its style counts as known.</summary>
    private const int MinMarks = 5;

    /// <summary>
    /// The opening mark the texts use, if one clearly prevails: at least <see cref="MinMarks"/> times and two thirds
    /// of all marks. Closing marks count for the opening mark they pair with – the recognition drops single opening
    /// marks far more often than closing ones, so openings alone would favour the marks of nested quotations.
    /// Otherwise <see langword="null"/>.
    /// </summary>
    public static char? Of(IEnumerable<string> texts)
    {
        ArgumentNullException.ThrowIfNull(texts);

        var counts = new Dictionary<char, int>();

        foreach (var text in texts)
        {
            CountMarks(text, counts);
        }

        if (counts.Count == 0)
        {
            return null;
        }

        var (mark, count) = counts.MaxBy(entry => entry.Value);
        var total = counts.Values.Sum();

        return count >= MinMarks && count * 3 >= total * 2 ? mark : null;
    }

    /// <summary>Where the closing mark for <paramref name="opening"/> goes before the speech tag <paramref name="tag"/>.</summary>
    public static int ClosingPosition(SpeechTag tag, char opening)
    {
        if (GermanOpening.Contains(opening, StringComparison.Ordinal))
        {
            return tag.Comma >= 0 ? tag.Comma : tag.Punctuation + 1;
        }

        return Math.Max(tag.Punctuation, tag.Comma) + 1;
    }

    /// <summary>Counts each quotation mark of <paramref name="text"/> under the opening mark of its pair.</summary>
    private static void CountMarks(string text, Dictionary<char, int> counts)
    {
        for (var index = 0; index < text.Length; index++)
        {
            char opening;

            if (QuotationMarks.IsOpeningAt(text, index))
            {
                opening = text[index];
            }
            else if (QuotationMarks.SurelyClosesAt(text, index))
            {
                opening = QuotationMarks.OpeningFor(text[index]);
            }
            else
            {
                continue;
            }

            counts[opening] = counts.GetValueOrDefault(opening) + 1;
        }
    }
}
