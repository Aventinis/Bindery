using Bindery.Core.Ocr;

namespace Bindery.Text.ReadingOrder;

/// <summary>
/// Removes a word the engine recognized twice where it split a line into pieces. At a line that bends towards the
/// gutter ML Kit ends one piece with a word and starts the next piece with the same word again: the two copies lie
/// on each other, so the pieces overlap side by side and <see cref="RowBuilder"/> could not join them. A copy counts
/// as repeated if the last word of one line and the first word of a line further right lie at the same height,
/// cover each other for most of their width and read alike; the copy with fewer characters is dropped (the one in
/// the right line if both have as many).
/// </summary>
internal static class RepeatedWords
{
    /// <summary>The copies share at least this share of the lower one's height …</summary>
    private const double MinVerticalShare = 0.5;

    /// <summary>… one is at most this many times as tall as the other (a drop cap beside a line is not a copy) …</summary>
    private const double MaxHeightRatio = 1.5;

    /// <summary>… and they cover at least this share of the narrower one's width.</summary>
    private const double MinSideShare = 0.5;

    /// <summary>A copy read only in part must keep at least this many letters or digits of the word.</summary>
    private const int MinPartLength = 3;

    /// <summary>Returns the lines without repeated copies; a line that held nothing but the copy is left out.</summary>
    public static List<OcrLine> Remove(IReadOnlyList<OcrLine> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var result = new List<OcrLine?>(lines);

        for (var left = 0; left < result.Count; left++)
        {
            for (var right = 0; right < result.Count; right++)
            {
                if (left != right)
                {
                    RemoveCopy(result, left, right);
                }
            }
        }

        return [.. result.OfType<OcrLine>()];
    }

    /// <summary>Drops one copy if the line at <paramref name="left"/> ends with the word the other line starts with.</summary>
    private static void RemoveCopy(List<OcrLine?> lines, int left, int right)
    {
        if (lines[left] is not { Words.Count: > 0 } first || lines[right] is not { Words.Count: > 0 } second)
        {
            return;
        }

        var end = first.Words.MaxBy(word => word.Bounds.Left)!;
        var start = second.Words.MinBy(word => word.Bounds.Left)!;
        var firstStart = first.Words.Min(word => word.Bounds.Left);
        var secondEnd = second.Words.Max(word => word.Bounds.Right);

        if (start.Bounds.Left <= firstStart || secondEnd <= end.Bounds.Right || !AreCopies(end, start))
        {
            return;
        }

        if (Letters(start.Text).Length > Letters(end.Text).Length)
        {
            Replace(lines, left, first, end, atStart: false);
        }
        else
        {
            Replace(lines, right, second, start, atStart: true);
        }
    }

    private static bool AreCopies(OcrWord end, OcrWord start)
    {
        var lower = Math.Min(end.Bounds.Height, start.Bounds.Height);
        var taller = Math.Max(end.Bounds.Height, start.Bounds.Height);

        if (lower <= 0 || taller > MaxHeightRatio * lower)
        {
            return false;
        }

        var vertical = Math.Min(end.Bounds.Bottom, start.Bounds.Bottom) - Math.Max(end.Bounds.Top, start.Bounds.Top);
        var side = Math.Min(end.Bounds.Right, start.Bounds.Right) - Math.Max(end.Bounds.Left, start.Bounds.Left);
        var narrower = Math.Min(end.Bounds.Width, start.Bounds.Width);

        return vertical >= MinVerticalShare * lower
            && narrower > 0
            && side >= MinSideShare * narrower
            && ReadAlike(end.Text, start.Text);
    }

    /// <summary>
    /// Whether the words have the same letters and digits (case ignored), or the shorter holds the beginning or the
    /// end of the longer: the engine sometimes reads only the part of the word on its side of the split.
    /// </summary>
    private static bool ReadAlike(string first, string second)
    {
        var one = Letters(first);
        var other = Letters(second);

        if (one.Length == 0 || other.Length == 0)
        {
            return false;
        }

        if (one == other)
        {
            return true;
        }

        var (shorter, longer) = one.Length < other.Length ? (one, other) : (other, one);

        return shorter.Length >= MinPartLength
            && (longer.StartsWith(shorter, StringComparison.Ordinal) || longer.EndsWith(shorter, StringComparison.Ordinal));
    }

    private static string Letters(string text)
    {
        return new string([.. text.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant)]);
    }

    /// <summary>
    /// Puts the line without the word in its place, or leaves it out if the word was all it held. A line whose text
    /// does not begin (or end) with the word stays as it is: the copy cannot be cut out of its text.
    /// </summary>
    private static void Replace(List<OcrLine?> lines, int index, OcrLine line, OcrWord word, bool atStart)
    {
        var text = line.Text.Trim();
        var copy = word.Text.Trim();
        var rest = Cut(text, copy, atStart);

        if (rest is null)
        {
            return;
        }

        var words = line.Words.Where(other => !ReferenceEquals(other, word)).ToList();

        lines[index] = words.Count == 0 || rest.Length == 0
            ? null
            : line with { Text = rest, Bounds = Around(words), Words = words };
    }

    /// <summary>The text without the copy at its start or end, or <see langword="null"/> if it is not there as a word.</summary>
    private static string? Cut(string text, string copy, bool atStart)
    {
        if (copy.Length == 0)
        {
            return null;
        }

        if (atStart)
        {
            var isWord = text.StartsWith(copy, StringComparison.Ordinal)
                && (text.Length == copy.Length || char.IsWhiteSpace(text[copy.Length]));

            return isWord ? text[copy.Length..].TrimStart() : null;
        }

        var isLastWord = text.EndsWith(copy, StringComparison.Ordinal)
            && (text.Length == copy.Length || char.IsWhiteSpace(text[^(copy.Length + 1)]));

        return isLastWord ? text[..^copy.Length].TrimEnd() : null;
    }

    private static OcrBoundingBox Around(List<OcrWord> words)
    {
        var left = words.Min(word => word.Bounds.Left);
        var top = words.Min(word => word.Bounds.Top);
        var right = words.Max(word => word.Bounds.Right);
        var bottom = words.Max(word => word.Bounds.Bottom);

        return new OcrBoundingBox(left, top, right - left, bottom - top);
    }
}
