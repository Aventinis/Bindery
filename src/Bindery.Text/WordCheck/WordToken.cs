namespace Bindery.Text.WordCheck;

/// <summary>Where a word of a line is broken, for the check for misread words.</summary>
internal static class WordToken
{
    private const string LineEndHyphens = "-‐‑\u00AD¬";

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
