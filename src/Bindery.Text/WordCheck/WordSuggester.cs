using Bindery.Core.Text;

namespace Bindery.Text.WordCheck;

/// <inheritdoc cref="IWordSuggester"/>
/// <remarks>
/// The book's vocabulary counts every word of every page given, case ignored, also those of checked pages. A
/// suggestion keeps the word's case because it changes only the misread letters (<see cref="OcrConfusions"/>).
/// </remarks>
internal sealed class WordSuggester : IWordSuggester
{
    public IReadOnlyList<PageWordSuggestions> Suggest(
        IReadOnlyList<PageWords> pages,
        IReadOnlyCollection<string> dismissedWords)
    {
        ArgumentNullException.ThrowIfNull(pages);
        ArgumentNullException.ThrowIfNull(dismissedWords);

        var vocabulary = CountWords(pages);
        var dismissed = new HashSet<string>(dismissedWords, StringComparer.OrdinalIgnoreCase);
        var result = new List<PageWordSuggestions>();

        foreach (var page in pages.Where(page => !page.IsChecked))
        {
            var suggestions = SuggestForPage(page, vocabulary, dismissed);

            if (suggestions.Count > 0)
            {
                result.Add(new PageWordSuggestions(page.PageId, suggestions));
            }
        }

        return result;
    }

    private static Dictionary<string, int> CountWords(IReadOnlyList<PageWords> pages)
    {
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var word in pages.SelectMany(page => page.Words))
        {
            counts[word.Text] = counts.GetValueOrDefault(word.Text) + 1;
        }

        return counts;
    }

    private static List<WordSuggestion> SuggestForPage(
        PageWords page,
        Dictionary<string, int> vocabulary,
        HashSet<string> dismissed)
    {
        var suggestions = new List<WordSuggestion>();
        var suggested = new HashSet<string>(StringComparer.Ordinal);

        foreach (var word in page.Words)
        {
            if (suggested.Contains(word.Text) || dismissed.Contains(word.Text))
            {
                continue;
            }

            if (SuggestionFor(word, vocabulary) is { } suggestion)
            {
                suggestions.Add(new WordSuggestion(word.Text, suggestion));
                suggested.Add(word.Text);
            }
        }

        return suggestions;
    }

    private static string? SuggestionFor(RecognizedWord word, Dictionary<string, int> vocabulary)
    {
        if (!IsCandidate(word))
        {
            return null;
        }

        var occurrences = vocabulary.GetValueOrDefault(word.Text);

        if (occurrences > WordSuggestionRules.MaxOccurrences)
        {
            return null;
        }

        string? best = null;
        var bestOccurrences = 0;

        foreach (var variant in OcrConfusions.Variants(word.Text))
        {
            var count = vocabulary.GetValueOrDefault(variant);

            if (count > bestOccurrences)
            {
                best = variant;
                bestOccurrences = count;
            }
        }

        var isFrequent = bestOccurrences >= WordSuggestionRules.MinSuggestionOccurrences
            && bestOccurrences >= WordSuggestionRules.MinRatio * Math.Max(occurrences, 1);

        return isFrequent ? best : null;
    }

    private static bool IsCandidate(RecognizedWord word)
    {
        return word.Confidence is < WordSuggestionRules.MaxConfidence
            && word.Text.Length >= WordSuggestionRules.MinLength
            && !word.Text.Any(char.IsDigit);
    }
}
