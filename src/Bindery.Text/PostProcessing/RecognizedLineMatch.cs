using Bindery.Core.Text;

namespace Bindery.Text.PostProcessing;

/// <summary>
/// Finds for the lines of an edited page the recognized lines they still are, so they can keep their metrics.
/// Lines are compared by their letters (<see cref="TextSimilarity"/>), so a corrected misreading still matches;
/// lines without letters, such as a page number, must be equal. The match keeps the order of both pages and
/// looks only a few lines ahead, so a line the user inserted or deleted does not shift the lines after it.
/// </summary>
internal static class RecognizedLineMatch
{
    /// <summary>A line matches a recognized line whose letters are at least this similar.</summary>
    public const double MinSimilarity = 0.8;

    /// <summary>How many recognized lines past the last match a line is compared with.</summary>
    public const int Window = 4;

    /// <summary>
    /// Returns for every line of <paramref name="edited"/> the metrics of the recognized line it matches, or
    /// <see langword="null"/> for a line that matches none.
    /// </summary>
    public static TextLineMetrics?[] Match(IReadOnlyList<TextLine> edited, IReadOnlyList<TextLine> recognized)
    {
        ArgumentNullException.ThrowIfNull(edited);
        ArgumentNullException.ThrowIfNull(recognized);

        var keys = recognized.Select(line => TextSimilarity.Key(line.Text)).ToList();
        var metrics = new TextLineMetrics?[edited.Count];
        var next = 0;

        for (var index = 0; index < edited.Count; index++)
        {
            var match = Find(edited[index], recognized, keys, next);

            if (match >= 0)
            {
                metrics[index] = recognized[match].Metrics;
                next = match + 1;
            }
        }

        return metrics;
    }

    /// <summary>The first recognized line from <paramref name="from"/> on within the window that matches, else −1.</summary>
    private static int Find(TextLine line, IReadOnlyList<TextLine> recognized, List<string> keys, int from)
    {
        var key = TextSimilarity.Key(line.Text);
        var to = Math.Min(recognized.Count, from + Window);

        for (var candidate = from; candidate < to; candidate++)
        {
            if (Matches(line.Text, key, recognized[candidate].Text, keys[candidate]))
            {
                return candidate;
            }
        }

        return -1;
    }

    private static bool Matches(string text, string key, string recognizedText, string recognizedKey)
    {
        if (key.Length == 0 || recognizedKey.Length == 0)
        {
            return key.Length == recognizedKey.Length && string.Equals(text.Trim(), recognizedText.Trim(), StringComparison.Ordinal);
        }

        return TextSimilarity.Ratio(key, recognizedKey) >= MinSimilarity;
    }
}
