using Bindery.Core.Text;

namespace Bindery.Text.PostProcessing;

/// <summary>
/// Removes running headers (<see cref="PageEdge.Top"/>) or footers (<see cref="PageEdge.Bottom"/>): the first or
/// last line of a page that recurs on nearby pages, compared by its letters (<see cref="TextSimilarity"/>) so that
/// recognition errors in small capitals do not hide it. Only that one line of a page is a candidate – the
/// title of a chapter's first page lies below the line with the chapter number and stays.
/// </summary>
/// <remarks>
/// A line recurring on <see cref="MinPages"/> or more pages is removed. On just two pages it must also be set
/// apart on one of them – centred, or separated from the text by a gap – so that two pages which happen to start
/// with the same short line of dialogue keep it. In doubt the line stays.
/// </remarks>
internal sealed class RunningLineRule(PageEdge edge) : IPageFurnitureRule
{
    /// <summary>Lines recurring on this many pages are running lines.</summary>
    private const int MinPages = 3;

    /// <summary>Candidates are compared with those of up to this many pages before them.</summary>
    private const int Window = 4;

    /// <summary>Two candidates match from this similarity on.</summary>
    private const double MinSimilarity = 0.8;

    /// <summary>A candidate has at least this many letters …</summary>
    private const int MinLetters = 4;

    /// <summary>… at most this many words …</summary>
    private const int MaxWords = 10;

    /// <summary>… and, if its position is known, leaves at least this much of the line free.</summary>
    private const double MinFreeWidth = 3;

    public PageEdge Edge { get; } = edge;

    public IReadOnlyList<RemovedLine> Apply(IReadOnlyList<PageDraft> pages)
    {
        ArgumentNullException.ThrowIfNull(pages);

        var candidates = Candidates(pages);
        var groups = Group(candidates);
        var removed = new List<RemovedLine>();
        var reason = Edge == PageEdge.Top ? RemovedLineReason.RunningHeader : RemovedLineReason.RunningFooter;

        foreach (var group in groups.Where(IsRunning))
        {
            foreach (var candidate in group.OrderBy(candidate => candidate.PageIndex))
            {
                var page = pages[candidate.PageIndex];
                page.Lines.RemoveAt(Edge == PageEdge.Top ? 0 : page.Lines.Count - 1);
                removed.Add(new RemovedLine(page.PageId, candidate.Line.Text, reason));
            }
        }

        return removed;
    }

    private List<Candidate> Candidates(IReadOnlyList<PageDraft> pages)
    {
        var candidates = new List<Candidate>();

        for (var index = 0; index < pages.Count; index++)
        {
            var lines = pages[index].Lines;

            // A page needs some text besides the candidate.
            if (lines.Count < 2)
            {
                continue;
            }

            var line = Edge == PageEdge.Top ? lines[0] : lines[^1];
            var key = TextSimilarity.Key(line.Text);

            if (IsEligible(line, key))
            {
                var gap = Edge == PageEdge.Top ? lines[1].Metrics?.GapBefore : line.Metrics?.GapBefore;
                candidates.Add(new Candidate(index, line, key, IsSetApart(line, gap)));
            }
        }

        return candidates;
    }

    private static bool IsEligible(TextLine line, string key)
    {
        if (key.Length < MinLetters || line.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length > MaxWords)
        {
            return false;
        }

        if (line.Metrics is not { } metrics)
        {
            // Without positions only a line that does not end like a sentence.
            return !".!?,;:".Contains(line.Text.TrimEnd()[^1], StringComparison.Ordinal);
        }

        return metrics.Height < LineShape.LargeHeight && metrics.Indent + metrics.RightGap >= MinFreeWidth;
    }

    private static bool IsSetApart(TextLine line, double? gap)
    {
        return line.Metrics is { } metrics && (LineShape.IsCentred(metrics) || gap >= LineShape.SeparatingGap);
    }

    /// <summary>Groups candidates that match a candidate of a nearby page.</summary>
    private static List<List<Candidate>> Group(List<Candidate> candidates)
    {
        var parents = Enumerable.Range(0, candidates.Count).ToArray();

        for (var index = 0; index < candidates.Count; index++)
        {
            for (var other = index - 1; other >= 0; other--)
            {
                if (candidates[index].PageIndex - candidates[other].PageIndex > Window)
                {
                    break;
                }

                if (TextSimilarity.Ratio(candidates[index].Key, candidates[other].Key) >= MinSimilarity)
                {
                    parents[Root(parents, index)] = Root(parents, other);
                }
            }
        }

        return Enumerable.Range(0, candidates.Count)
            .GroupBy(index => Root(parents, index))
            .Select(group => group.Select(index => candidates[index]).ToList())
            .ToList();
    }

    private static int Root(int[] parents, int index)
    {
        while (parents[index] != index)
        {
            parents[index] = parents[parents[index]];
            index = parents[index];
        }

        return index;
    }

    private static bool IsRunning(List<Candidate> group)
    {
        return group.Count >= MinPages || (group.Count == 2 && group.Any(candidate => candidate.IsSetApart));
    }

    private sealed record Candidate(int PageIndex, TextLine Line, string Key, bool IsSetApart);
}
