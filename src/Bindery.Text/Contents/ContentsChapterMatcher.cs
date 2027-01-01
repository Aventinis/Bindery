using Bindery.Core.Models;
using Bindery.Core.Text;
using Bindery.Text.Chapters;

namespace Bindery.Text.Contents;

/// <inheritdoc cref="IContentsChapterMatcher"/>
/// <remarks>
/// The entries' numbers are repaired first (<see cref="ContentsNumbers"/>) and found among the printed page
/// numbers (<see cref="PrintedPageNumbers"/>). On an entry's page a suggestion confirms the entry if its title
/// matches (<see cref="ContentsTitle.Matches"/>); otherwise a paragraph that is the title – alone or after a
/// chapter number – becomes a new suggestion. The contents cover the book if at least <see cref="MinConfirmed"/>
/// entries and <see cref="MinCoverage"/> of the entries whose page the book holds are confirmed; then a suggestion
/// between the first and the last confirmed chapter that no entry confirms is dropped. Suggestions before or after
/// them stay: a contents page may be missing from the photos.
/// </remarks>
internal sealed class ContentsChapterMatcher : IContentsChapterMatcher
{
    /// <summary>The contents cover the book only with at least this many confirmed entries …</summary>
    internal const int MinConfirmed = 3;

    /// <summary>… and this share of the entries whose page the book holds.</summary>
    internal const double MinCoverage = 0.8;

    public IReadOnlyList<ChapterSuggestion> Match(
        BookText text,
        IReadOnlyList<Guid> pageOrder,
        IReadOnlyList<ContentsEntry> contents,
        IReadOnlyList<ChapterSuggestion> suggestions)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(pageOrder);
        ArgumentNullException.ThrowIfNull(contents);
        ArgumentNullException.ThrowIfNull(suggestions);

        if (contents.Count == 0)
        {
            return suggestions;
        }

        var numbers = PrintedPageNumbers.Of(pageOrder, text.RemovedLines);
        var pagesByNumber = pageOrder.Where(numbers.ContainsKey).ToLookup(page => numbers[page]);
        var paragraphs = ParagraphsByPage(text.Paragraphs);
        var candidates = suggestions.Select(suggestion => new Candidate(suggestion, IsConfirmed: false)).ToList();
        var entriesOnPages = 0;

        foreach (var entry in ContentsNumbers.Repair(contents))
        {
            var pages = pagesByNumber[entry.PageNumber].ToList();

            if (pages.Count > 0)
            {
                entriesOnPages++;
                Place(candidates, paragraphs, pages, entry);
            }
        }

        var order = Order(pageOrder);
        var confirmed = candidates.Count(candidate => candidate.IsConfirmed);

        if (confirmed >= MinConfirmed && confirmed >= MinCoverage * entriesOnPages)
        {
            candidates = DropUnconfirmed(candidates, order);
        }

        return [.. candidates.Select(candidate => candidate.Suggestion).OrderBy(suggestion => Position(suggestion, order))];
    }

    /// <summary>Confirms or adds the entry's chapter on the first of its pages where its title is found.</summary>
    private static void Place(List<Candidate> candidates, Dictionary<Guid, List<TextParagraph>> paragraphs, List<Guid> pages, ContentsEntry entry)
    {
        foreach (var page in pages)
        {
            if (Confirm(candidates, page, entry) || Add(candidates, paragraphs, page, entry))
            {
                return;
            }
        }
    }

    /// <summary>Confirms a suggestion on <paramref name="page"/> whose title matches the entry and takes its title.</summary>
    private static bool Confirm(List<Candidate> candidates, Guid page, ContentsEntry entry)
    {
        var index = candidates.FindIndex(candidate => !candidate.IsConfirmed
            && candidate.Suggestion.PageId == page
            && ContentsTitle.Matches(candidate.Suggestion.Title, entry.Title));

        if (index < 0)
        {
            return false;
        }

        candidates[index] = new Candidate(candidates[index].Suggestion with { Title = entry.Title }, IsConfirmed: true);

        return true;
    }

    /// <summary>Suggests the paragraph of <paramref name="page"/> that is the entry's title, if there is one.</summary>
    private static bool Add(List<Candidate> candidates, Dictionary<Guid, List<TextParagraph>> paragraphs, Guid page, ContentsEntry entry)
    {
        if (!paragraphs.TryGetValue(page, out var onPage))
        {
            return false;
        }

        for (var index = 0; index < onPage.Count; index++)
        {
            if (!StartsChapter(onPage, index, entry))
            {
                continue;
            }

            var suggestion = new ChapterSuggestion(page, index, entry.Title, LevelOf(entry, onPage[index]));
            var existing = candidates.FindIndex(candidate => candidate.Suggestion.PageId == page && candidate.Suggestion.Paragraph == index);

            if (existing >= 0 && candidates[existing].IsConfirmed)
            {
                continue;
            }

            if (existing >= 0)
            {
                candidates[existing] = new Candidate(suggestion, IsConfirmed: true);
            }
            else
            {
                candidates.Add(new Candidate(suggestion, IsConfirmed: true));
            }

            return true;
        }

        return false;
    }

    /// <summary>A part if the entry's title or the paragraph it starts at names a numbered part of the book.</summary>
    private static ChapterLevel LevelOf(ContentsEntry entry, TextParagraph start)
    {
        var isPart = ChapterHeadingPattern.IsPartHeading(entry.Title) || ChapterHeadingPattern.IsPartHeading(start.Text);

        return isPart ? ChapterLevel.Part : ChapterLevel.Chapter;
    }

    /// <summary>Whether the paragraph is the entry's title, alone or after a chapter number ("3", "Chapter 3").</summary>
    private static bool StartsChapter(List<TextParagraph> onPage, int index, ContentsEntry entry)
    {
        var paragraph = onPage[index].Text;

        if (paragraph.Length > ChapterSuggester.MaxTitleLength)
        {
            return false;
        }

        if (ContentsTitle.IsSame(paragraph, entry.Title))
        {
            return true;
        }

        if (index + 1 >= onPage.Count || !(ChapterHeadingPattern.IsNumber(paragraph) || ChapterHeadingPattern.IsChapterHeading(paragraph)))
        {
            return false;
        }

        var next = onPage[index + 1].Text;

        return next.Length <= ChapterSuggester.MaxTitleLength
            && (ContentsTitle.IsSame(next, entry.Title) || ContentsTitle.IsSame(paragraph + " " + next, entry.Title));
    }

    /// <summary>The suggestions without the unconfirmed ones between the first and the last confirmed chapter.</summary>
    private static List<Candidate> DropUnconfirmed(List<Candidate> candidates, Dictionary<Guid, int> order)
    {
        var confirmed = candidates.Where(candidate => candidate.IsConfirmed).Select(candidate => Position(candidate.Suggestion, order)).ToList();
        var first = confirmed.Min();
        var last = confirmed.Max();

        return candidates.Where(candidate => candidate.IsConfirmed || !IsBetween(Position(candidate.Suggestion, order), first, last)).ToList();
    }

    private static bool IsBetween((int Page, int Paragraph) position, (int Page, int Paragraph) first, (int Page, int Paragraph) last)
    {
        return position.CompareTo(first) > 0 && position.CompareTo(last) < 0;
    }

    /// <summary>For each page, the paragraphs that begin on it, in order.</summary>
    private static Dictionary<Guid, List<TextParagraph>> ParagraphsByPage(IReadOnlyList<TextParagraph> paragraphs)
    {
        var byPage = new Dictionary<Guid, List<TextParagraph>>();

        foreach (var paragraph in paragraphs)
        {
            if (!byPage.TryGetValue(paragraph.PageId, out var onPage))
            {
                onPage = [];
                byPage[paragraph.PageId] = onPage;
            }

            onPage.Add(paragraph);
        }

        return byPage;
    }

    private static Dictionary<Guid, int> Order(IReadOnlyList<Guid> pageOrder)
    {
        var order = new Dictionary<Guid, int>();

        for (var index = 0; index < pageOrder.Count; index++)
        {
            order.TryAdd(pageOrder[index], index);
        }

        return order;
    }

    private static (int Page, int Paragraph) Position(ChapterSuggestion suggestion, Dictionary<Guid, int> order)
    {
        return (order.GetValueOrDefault(suggestion.PageId, int.MaxValue), suggestion.Paragraph);
    }

    /// <summary>A suggestion and whether an entry of the contents confirmed it.</summary>
    private sealed record Candidate(ChapterSuggestion Suggestion, bool IsConfirmed);
}
