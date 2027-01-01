using System.Collections.Frozen;

namespace Bindery.Text.Typography;

/// <summary>
/// Words that start with an apostrophe because letters were left out (<c>'em</c>, <c>rock 'n' roll</c>,
/// <c>'s geht</c>): a straight mark before them is an apostrophe, not an opening mark. Short, curated lists.
/// </summary>
internal static class Elisions
{
    private static readonly FrozenSet<string> _english = new[]
    {
        "n", "em", "tis", "twas", "cause", "til", "bout",
    }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    private static readonly FrozenSet<string> _german = new[]
    {
        "s", "n", "ne", "nen", "nem", "ner", "rein", "raus", "rauf", "rüber", "runter",
    }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>Whether the word that starts at <paramref name="start"/> is an elision of the convention.</summary>
    public static bool IsAt(string text, int start, TypographicConvention convention)
    {
        ArgumentNullException.ThrowIfNull(text);

        var words = convention switch
        {
            TypographicConvention.English => _english,
            TypographicConvention.GermanGuillemets or TypographicConvention.GermanLow => _german,
            _ => null,
        };

        if (words is null)
        {
            return false;
        }

        var end = start;

        while (end < text.Length && char.IsLetter(text[end]))
        {
            end++;
        }

        return end > start && words.Contains(text[start..end]);
    }
}
