using System.Text.RegularExpressions;

namespace Bindery.Core.Text;

/// <summary>
/// A word that was probably misread and the word it most likely is, e.g. "Madchen" → "Mädchen".
/// </summary>
/// <param name="Word">The word as recognized, without the punctuation around it.</param>
/// <param name="Suggestion">The suggested word, in the same case as <paramref name="Word"/>.</param>
public sealed record WordSuggestion(string Word, string Suggestion)
{
    private static readonly TimeSpan _matchTimeout = TimeSpan.FromSeconds(1);

    /// <summary>Whether <paramref name="text"/> contains the word as a whole word (not as part of another word).</summary>
    public bool IsIn(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        return WholeWord().IsMatch(text);
    }

    /// <summary>Where the word first occurs as a whole word in <paramref name="text"/>, or -1.</summary>
    public int FindIn(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var match = WholeWord().Match(text);

        return match.Success ? match.Index : -1;
    }

    /// <summary>Replaces every occurrence of the word as a whole word in <paramref name="text"/> by the suggestion.</summary>
    public string ApplyTo(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        return WholeWord().Replace(text, Suggestion.Replace("$", "$$", StringComparison.Ordinal));
    }

    private Regex WholeWord()
    {
        var pattern = $@"(?<![\p{{L}}\p{{N}}]){Regex.Escape(Word)}(?![\p{{L}}\p{{N}}])";

        return new Regex(pattern, RegexOptions.CultureInvariant, _matchTimeout);
    }
}
