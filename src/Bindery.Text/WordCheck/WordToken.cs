namespace Bindery.Text.WordCheck;

/// <summary>How a word of a line is read for the check for misread words.</summary>
internal static class WordToken
{
    private static readonly char[] _punctuation = "\"'“”‘’„‚«»()[]{}.,;:!?…*-–—‐‑".ToCharArray();

    private const string LineEndHyphens = "-‐‑\u00AD¬";

    /// <summary>The word without the punctuation around it; empty if it is only punctuation.</summary>
    public static string Core(string word)
    {
        ArgumentNullException.ThrowIfNull(word);

        return word.Trim().Trim(_punctuation);
    }

    /// <summary>Whether the "word" is only a hyphen, as text recognition sometimes reports the hyphen of a broken word.</summary>
    public static bool IsHyphen(string word)
    {
        ArgumentNullException.ThrowIfNull(word);

        var text = word.Trim();

        return text.Length == 1 && LineEndHyphens.Contains(text[0], StringComparison.Ordinal);
    }

    /// <summary>Whether the word ends with a hyphen after a letter, as the first part of a word broken at a line end.</summary>
    public static bool IsBroken(string word)
    {
        ArgumentNullException.ThrowIfNull(word);

        var text = word.TrimEnd();

        return text.Length >= 2
            && LineEndHyphens.Contains(text[^1], StringComparison.Ordinal)
            && char.IsLetter(text[^2]);
    }
}
