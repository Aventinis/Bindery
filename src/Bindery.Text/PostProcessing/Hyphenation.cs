namespace Bindery.Text.PostProcessing;

/// <summary>
/// Decides what a hyphen at the end of a line means. A word broken at a syllable is joined
/// (<c>hyphen-</c> + <c>ation</c>); a real hyphen stays: before a capital (<c>East-</c> + <c>West</c>), a digit or
/// a word that already holds a hyphen (<c>mother-in-</c> + <c>law</c>), and when the book itself spells the word
/// with a hyphen more often than without (<c>north-</c> + <c>south</c>). Before a conjunction the hyphen
/// stands for a left-out part (<c>Vor-</c> + <c>und Nachteile</c>) and keeps its space.
/// </summary>
internal static class Hyphenation
{
    /// <summary>Hyphens a line may end with; the soft hyphen and <c>¬</c> are always joined.</summary>
    private const string Hyphens = "-‐‑";

    private const string SoftHyphens = "\u00AD¬";

    /// <summary>Characters that may surround a word: quotes, brackets and punctuation.</summary>
    private static readonly char[] _wordPunctuation = "\"'“”‘’„‚«»()[]{}.,;:!?…".ToCharArray();

    private static readonly HashSet<string> _conjunctions = new(StringComparer.OrdinalIgnoreCase)
    {
        "und", "oder", "bzw", "sowie", "bis", "and", "or", "nor",
    };

    /// <summary>Whether <paramref name="line"/> ends with a hyphen after a letter.</summary>
    public static bool EndsWithHyphen(string line)
    {
        ArgumentNullException.ThrowIfNull(line);

        var text = line.TrimEnd();

        return text.Length >= 2
            && (Hyphens.Contains(text[^1], StringComparison.Ordinal) || SoftHyphens.Contains(text[^1], StringComparison.Ordinal))
            && char.IsLetter(text[^2]);
    }

    /// <summary>Whether <paramref name="line"/> starts with a lower-case letter, as the rest of a broken word does.</summary>
    public static bool StartsLowerCase(string line)
    {
        ArgumentNullException.ThrowIfNull(line);

        var text = line.TrimStart();

        return text.Length > 0 && char.IsLower(text[0]);
    }

    /// <summary>
    /// Joins <paramref name="left"/>, which ends with a hyphen (<see cref="EndsWithHyphen"/>), and the next line
    /// <paramref name="right"/>.
    /// </summary>
    public static string Join(string left, string right, BookVocabulary vocabulary)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        ArgumentNullException.ThrowIfNull(vocabulary);

        var start = left.TrimEnd();
        var rest = right.TrimStart();

        if (SoftHyphens.Contains(start[^1], StringComparison.Ordinal))
        {
            return start[..^1] + rest;
        }

        var stem = LastWord(start[..^1]);
        var next = FirstWord(rest);

        if (next.Length == 0 || !char.IsLetter(next[0]) || char.IsUpper(next[0]) || stem.Contains('-', StringComparison.Ordinal))
        {
            return start + rest;
        }

        if (_conjunctions.Contains(next))
        {
            return start + " " + rest;
        }

        var joined = vocabulary.Count(stem + next);
        var hyphenated = vocabulary.Count(stem + "-" + next);

        return hyphenated > joined ? start + rest : start[..^1] + rest;
    }

    private static string LastWord(string text)
    {
        var space = text.LastIndexOf(' ');

        return text[(space + 1)..].TrimStart(_wordPunctuation);
    }

    /// <summary>The first word of <paramref name="text"/> without the punctuation around it.</summary>
    private static string FirstWord(string text)
    {
        var space = text.IndexOf(' ', StringComparison.Ordinal);
        var word = space < 0 ? text : text[..space];

        return word.TrimEnd(_wordPunctuation);
    }
}
