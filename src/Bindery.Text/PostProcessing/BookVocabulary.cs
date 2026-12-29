namespace Bindery.Text.PostProcessing;

/// <summary>
/// How often each word occurs in a book, ignoring case and the punctuation around it. The book's own spelling
/// decides whether a hyphen at a line end is real (<see cref="Hyphenation"/>) – no dictionary needed, fully offline.
/// </summary>
internal sealed class BookVocabulary
{
    private static readonly char[] _wordPunctuation = "\"'“”‘’„‚«»()[]{}.,;:!?…-–—‐‑".ToCharArray();

    private readonly Dictionary<string, int> _counts = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Counts the words of <paramref name="lines"/>; the broken word at a line's end does not count.</summary>
    public static BookVocabulary From(IEnumerable<string> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var vocabulary = new BookVocabulary();

        foreach (var line in lines)
        {
            vocabulary.Add(line);
        }

        return vocabulary;
    }

    /// <summary>How often <paramref name="word"/> occurs.</summary>
    public int Count(string word)
    {
        ArgumentNullException.ThrowIfNull(word);

        return _counts.GetValueOrDefault(word.Trim(_wordPunctuation));
    }

    private void Add(string line)
    {
        var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var count = Hyphenation.EndsWithHyphen(line) ? words.Length - 1 : words.Length;

        for (var index = 0; index < count; index++)
        {
            var word = words[index].Trim(_wordPunctuation);

            if (word.Length > 0)
            {
                _counts[word] = _counts.GetValueOrDefault(word) + 1;
            }
        }
    }
}
