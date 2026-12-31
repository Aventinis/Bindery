using Bindery.Text.PostProcessing;

namespace Bindery.Text.Contents;

/// <summary>
/// Compares a title from the table of contents with a heading of the book text by their letters
/// (<see cref="TextSimilarity"/>), so recognition errors on either side do not matter.
/// </summary>
internal static class ContentsTitle
{
    /// <summary>Keys at least this similar are the same title.</summary>
    public const double MinSimilarity = 0.8;

    /// <summary>Shorter keys must be equal.</summary>
    private const int MinKeyLength = 4;

    /// <summary>A title of at least this many letters may be the start or the end of a longer one.</summary>
    private const int MinPartLength = 6;

    /// <summary>Whether <paramref name="text"/> is the title <paramref name="title"/>.</summary>
    public static bool IsSame(string text, string title)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(title);

        return AreSame(TextSimilarity.Key(text), TextSimilarity.Key(title));
    }

    /// <summary>
    /// Whether <paramref name="heading"/> is the title <paramref name="title"/> or begins or ends with it – or the
    /// other way round: "Chapter 3 – The Journey" in the book text is "The Journey" in the contents.
    /// </summary>
    public static bool Matches(string heading, string title)
    {
        ArgumentNullException.ThrowIfNull(heading);
        ArgumentNullException.ThrowIfNull(title);

        var first = TextSimilarity.Key(heading);
        var second = TextSimilarity.Key(title);

        if (AreSame(first, second))
        {
            return true;
        }

        var (shorter, longer) = first.Length <= second.Length ? (first, second) : (second, first);

        if (shorter.Length < MinPartLength || longer.Length == shorter.Length)
        {
            return false;
        }

        return AreSame(longer[..shorter.Length], shorter) || AreSame(longer[^shorter.Length..], shorter);
    }

    private static bool AreSame(string first, string second)
    {
        if (first.Length == 0 || second.Length == 0)
        {
            return false;
        }

        if (first.Length < MinKeyLength || second.Length < MinKeyLength)
        {
            return first == second;
        }

        return TextSimilarity.Ratio(first, second) >= MinSimilarity;
    }
}
