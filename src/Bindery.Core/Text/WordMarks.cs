using Bindery.Core.Models;
using Bindery.Core.Ocr;

namespace Bindery.Core.Text;

/// <summary>
/// The one rule which words of a page the review marks: the probably misread words with a suggestion first, then
/// the words text recognition read with low confidence – each word once, and only while it still stands in the text
/// the user edits. A page the user edited has no marks: its text counts as checked.
/// </summary>
public static class WordMarks
{
    /// <summary>The marks of <paramref name="review"/> for the text <paramref name="text"/> in the editor.</summary>
    /// <param name="review">The page under review; its <see cref="PageReview.Words"/> place the marks in the image.</param>
    /// <param name="suggestions">The page's suggestions (<see cref="IWordSuggestionService"/>).</param>
    /// <param name="text">The text in the editor, which may differ from the stored one.</param>
    public static IReadOnlyList<WordMark> Find(PageReview review, IEnumerable<WordSuggestion> suggestions, string text)
    {
        ArgumentNullException.ThrowIfNull(review);
        ArgumentNullException.ThrowIfNull(suggestions);
        ArgumentNullException.ThrowIfNull(text);

        if (review.IsEdited)
        {
            return [];
        }

        var words = review.Words?.Words ?? [];
        var marks = new List<WordMark>();
        var marked = new HashSet<string>(StringComparer.Ordinal);

        foreach (var suggestion in suggestions)
        {
            if (marked.Add(suggestion.Word) && suggestion.IsIn(text))
            {
                var boxes = BoxesOf(words, suggestion.Word, onlyUncertain: false);
                marks.Add(new WordMark(suggestion.Word, WordMarkKind.Suggestion, suggestion.Suggestion, boxes));
            }
        }

        foreach (var word in words.Where(word => TextConfidence.IsUncertainWord(word.Confidence)))
        {
            if (word.Text.Length > 0 && marked.Add(word.Text) && WordText.IndexOfWhole(text, word.Text) >= 0)
            {
                marks.Add(new WordMark(word.Text, WordMarkKind.Uncertain, null, BoxesOf(words, word.Text, onlyUncertain: true)));
            }
        }

        return marks;
    }

    private static List<OcrBoundingBox> BoxesOf(IReadOnlyList<ReviewWord> words, string text, bool onlyUncertain)
    {
        return words
            .Where(word => word.Text == text && (!onlyUncertain || TextConfidence.IsUncertainWord(word.Confidence)))
            .Select(word => word.Bounds)
            .ToList();
    }
}
