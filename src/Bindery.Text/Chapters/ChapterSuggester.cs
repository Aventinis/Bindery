using Bindery.Core.Models;
using Bindery.Core.Text;
using Bindery.Text.PostProcessing;

namespace Bindery.Text.Chapters;

/// <inheritdoc cref="IChapterSuggester"/>
/// <remarks>
/// A paragraph opens a chapter if it is a chapter heading by its wording (<see cref="ChapterHeadingPattern"/>),
/// a heading that is only a number, or a heading at the top of its page. Headings right after it on the same page
/// (the title below "Chapter 3") become part of the title. A heading at the top of a page that also stands at the
/// top of another page repeats like a running header and is no chapter; neither is a heading that repeats the
/// book's title, nor one without letters or digits (a scene break such as <c>* * *</c>). A numbered part of the
/// book (<see cref="ChapterHeadingPattern.IsPartHeading"/>) is suggested as a part.
/// </remarks>
internal sealed class ChapterSuggester : IChapterSuggester
{
    /// <summary>At most this many headings after the first become part of the title.</summary>
    internal const int MaxTitleHeadings = 2;

    /// <summary>A heading at the top of a page longer than this is no chapter title.</summary>
    internal const int MaxTitleLength = 100;

    /// <summary>Keys at least this similar count as the same text.</summary>
    internal const double SameText = 0.8;

    /// <summary>Shorter keys are compared exactly, not by similarity.</summary>
    private const int MinKeyLength = 4;

    public IReadOnlyList<ChapterSuggestion> Suggest(BookText text, string bookTitle)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(bookTitle);

        var paragraphs = text.Paragraphs;
        var indexOnPage = IndexOnPage(paragraphs);
        var repeated = RepeatedPageTopKeys(paragraphs);
        var titleKey = TextSimilarity.Key(bookTitle);
        var suggestions = new List<ChapterSuggestion>();

        for (var index = 0; index < paragraphs.Count; index++)
        {
            var paragraph = paragraphs[index];

            if (!OpensChapter(paragraph, repeated) || IsSame(TextSimilarity.Key(paragraph.Text), titleKey))
            {
                continue;
            }

            var titleEnd = TitleEnd(paragraphs, index);
            var title = Title(paragraphs, index, titleEnd);
            var level = ChapterHeadingPattern.IsPartHeading(paragraph.Text) ? ChapterLevel.Part : ChapterLevel.Chapter;
            suggestions.Add(new ChapterSuggestion(paragraph.PageId, indexOnPage[index], title, level));
            index = titleEnd - 1;
        }

        return suggestions;
    }

    private static bool OpensChapter(TextParagraph paragraph, HashSet<string> repeated)
    {
        if (ChapterHeadingPattern.IsChapterHeading(paragraph.Text))
        {
            return true;
        }

        if (paragraph.Kind != TextParagraphKind.Heading)
        {
            return false;
        }

        if (ChapterHeadingPattern.IsNumber(paragraph.Text))
        {
            return true;
        }

        return paragraph.StartsPage
            && paragraph.Text.Length <= MaxTitleLength
            && paragraph.Text.Count(char.IsLetter) >= 2
            && !repeated.Contains(RepeatKey(paragraph.Text));
    }

    /// <summary>The index after the last paragraph that belongs to the title starting at <paramref name="start"/>.</summary>
    private static int TitleEnd(IReadOnlyList<TextParagraph> paragraphs, int start)
    {
        var end = start + 1;

        while (end < paragraphs.Count
            && end - start <= MaxTitleHeadings
            && paragraphs[end].Kind == TextParagraphKind.Heading
            && paragraphs[end].PageId == paragraphs[start].PageId
            && paragraphs[end].Text.Any(char.IsLetterOrDigit)
            && !ChapterHeadingPattern.IsChapterHeading(paragraphs[end].Text))
        {
            end++;
        }

        return end;
    }

    /// <summary>Joins the headings of a title: "Chapter 3 – The Journey", or "Chapter 3: The Journey".</summary>
    private static string Title(IReadOnlyList<TextParagraph> paragraphs, int start, int end)
    {
        var title = paragraphs[start].Text.Trim();

        for (var index = start + 1; index < end; index++)
        {
            var separator = title[^1] is '.' or ':' or '–' or '—' or '-' ? " " : " – ";
            title += separator + paragraphs[index].Text.Trim();
        }

        return title;
    }

    /// <summary>For each paragraph, how many paragraphs start on its page before it.</summary>
    private static int[] IndexOnPage(IReadOnlyList<TextParagraph> paragraphs)
    {
        var indices = new int[paragraphs.Count];

        for (var index = 1; index < paragraphs.Count; index++)
        {
            var samePage = paragraphs[index].PageId == paragraphs[index - 1].PageId;
            indices[index] = samePage ? indices[index - 1] + 1 : 0;
        }

        return indices;
    }

    /// <summary>The keys of headings that stand at the top of more than one page.</summary>
    private static HashSet<string> RepeatedPageTopKeys(IReadOnlyList<TextParagraph> paragraphs)
    {
        var keys = paragraphs
            .Where(paragraph => paragraph.StartsPage && paragraph.Kind == TextParagraphKind.Heading)
            .Select(paragraph => RepeatKey(paragraph.Text))
            .Where(key => key.Length > 0)
            .ToList();
        var repeated = new HashSet<string>(StringComparer.Ordinal);

        for (var first = 0; first < keys.Count; first++)
        {
            for (var second = first + 1; second < keys.Count; second++)
            {
                if (IsSame(keys[first], keys[second]))
                {
                    repeated.Add(keys[first]);
                    repeated.Add(keys[second]);
                }
            }
        }

        return repeated;
    }

    /// <summary>
    /// Letters and digits in lower case: unlike a running header, "Day 1" and "Day 2" are different titles.
    /// </summary>
    private static string RepeatKey(string text)
    {
        return string.Concat(text.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant));
    }

    private static bool IsSame(string first, string second)
    {
        if (first.Length == 0 || second.Length == 0)
        {
            return false;
        }

        if (first.Length < MinKeyLength || second.Length < MinKeyLength)
        {
            return first == second;
        }

        return TextSimilarity.Ratio(first, second) >= SameText;
    }
}
