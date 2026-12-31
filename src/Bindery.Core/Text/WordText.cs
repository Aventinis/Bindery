using System.Text.RegularExpressions;

namespace Bindery.Core.Text;

/// <summary>
/// How a word of a text is compared: without the punctuation around it, and only as a whole word – not as part of
/// another word.
/// </summary>
public static class WordText
{
    private static readonly TimeSpan _matchTimeout = TimeSpan.FromSeconds(1);

    private static readonly char[] _punctuation = "\"'“”‘’„‚«»()[]{}.,;:!?…*-–—‐‑".ToCharArray();

    /// <summary>The word without the punctuation around it, e.g. "Anna" for "„Anna,"; empty if it is only punctuation.</summary>
    public static string Core(string word)
    {
        ArgumentNullException.ThrowIfNull(word);

        return word.Trim().Trim(_punctuation);
    }

    /// <summary>Where <paramref name="word"/> first occurs as a whole word in <paramref name="text"/>, or -1.</summary>
    public static int IndexOfWhole(string text, string word)
    {
        ArgumentNullException.ThrowIfNull(text);

        var match = WholeWord(word).Match(text);

        return match.Success ? match.Index : -1;
    }

    /// <summary>Replaces every occurrence of <paramref name="word"/> as a whole word in <paramref name="text"/>.</summary>
    public static string ReplaceWhole(string text, string word, string replacement)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(replacement);

        return WholeWord(word).Replace(text, replacement.Replace("$", "$$", StringComparison.Ordinal));
    }

    private static Regex WholeWord(string word)
    {
        ArgumentException.ThrowIfNullOrEmpty(word);

        var pattern = $@"(?<![\p{{L}}\p{{N}}]){Regex.Escape(word)}(?![\p{{L}}\p{{N}}])";

        return new Regex(pattern, RegexOptions.CultureInvariant, _matchTimeout);
    }
}
