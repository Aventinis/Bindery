namespace Bindery.Core.Text;

/// <summary>
/// A word that was probably misread and the word it most likely is, e.g. "Madchen" → "Mädchen".
/// </summary>
/// <param name="Word">The word as recognized, without the punctuation around it.</param>
/// <param name="Suggestion">The suggested word, in the same case as <paramref name="Word"/>.</param>
public sealed record WordSuggestion(string Word, string Suggestion)
{
    /// <summary>Whether <paramref name="text"/> contains the word as a whole word (not as part of another word).</summary>
    public bool IsIn(string text)
    {
        return FindIn(text) >= 0;
    }

    /// <summary>Where the word first occurs as a whole word in <paramref name="text"/>, or -1.</summary>
    public int FindIn(string text)
    {
        return WordText.IndexOfWhole(text, Word);
    }

    /// <summary>Replaces every occurrence of the word as a whole word in <paramref name="text"/> by the suggestion.</summary>
    public string ApplyTo(string text)
    {
        return WordText.ReplaceWhole(text, Word, Suggestion);
    }
}
