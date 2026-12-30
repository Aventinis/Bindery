using Bindery.Core.Ocr;
using Bindery.Core.Text;
using Bindery.Text.PostProcessing;

namespace Bindery.Text.WordCheck;

/// <inheritdoc cref="IPageWordExtractor"/>
/// <remarks>
/// A word broken at a line end is left out, both its part before the hyphen and the first word of the next line:
/// joined, it would not stand in any line of the text the user edits, so a suggestion for it could not be applied.
/// </remarks>
internal sealed class PageWordExtractor : IPageWordExtractor
{
    public PageWords FromLayout(Guid pageId, OcrResult layout)
    {
        ArgumentNullException.ThrowIfNull(layout);

        var words = new List<RecognizedWord>();

        foreach (var block in layout.Blocks)
        {
            var continues = false;

            foreach (var line in block.Lines)
            {
                var texts = line.Words.Select(word => word.Text).ToList();
                var confidences = line.Words.Select(word => Clamp(word.Confidence)).ToList();
                continues = AddLine(texts, confidences, continues, words);
            }
        }

        return new PageWords(pageId, words, IsChecked: false);
    }

    public PageWords FromText(Guid pageId, string text, bool isChecked)
    {
        ArgumentNullException.ThrowIfNull(text);

        var words = new List<RecognizedWord>();
        var continues = false;

        foreach (var line in text.Split('\n'))
        {
            var content = WithoutHeadingMarker(line);
            var texts = content.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).ToList();
            var confidences = texts.Select(_ => (double?)null).ToList();

            // A blank line ends a paragraph: nothing continues across it.
            continues = texts.Count > 0 && AddLine(texts, confidences, continues, words);
        }

        return new PageWords(pageId, words, isChecked);
    }

    /// <summary>Adds the whole words of a line and returns whether its last word continues on the next line.</summary>
    private static bool AddLine(
        IReadOnlyList<string> texts,
        IReadOnlyList<double?> confidences,
        bool continuesFromBefore,
        List<RecognizedWord> words)
    {
        var brokenWords = BrokenWordsAtTheEnd(texts);

        for (var index = 0; index < texts.Count; index++)
        {
            var isContinuation = index == 0 && continuesFromBefore;
            var isBroken = index >= texts.Count - brokenWords;

            if (isContinuation || isBroken)
            {
                continue;
            }

            var core = WordToken.Core(texts[index]);

            if (core.Length > 0)
            {
                words.Add(new RecognizedWord(core, confidences[index]));
            }
        }

        return brokenWords > 0;
    }

    /// <summary>
    /// How many words at the end of the line belong to a word broken there: the word with its hyphen, or the word
    /// and the hyphen on its own; 0 if the line ends with a whole word.
    /// </summary>
    private static int BrokenWordsAtTheEnd(IReadOnlyList<string> texts)
    {
        if (texts.Count > 0 && WordToken.IsBroken(texts[^1]))
        {
            return 1;
        }

        var endsWithLoneHyphen = texts.Count >= 2
            && WordToken.IsHyphen(texts[^1])
            && texts[^2].TrimEnd() is { Length: > 0 } before
            && char.IsLetter(before[^1]);

        return endsWithLoneHyphen ? 2 : 0;
    }

    private static string WithoutHeadingMarker(string line)
    {
        return line.StartsWith(EditableTextFormat.HeadingMarker, StringComparison.Ordinal)
            ? line[EditableTextFormat.HeadingMarker.Length..]
            : line;
    }

    private static double? Clamp(double? confidence)
    {
        return confidence is { } value ? Math.Clamp(value, 0, 1) : null;
    }
}
