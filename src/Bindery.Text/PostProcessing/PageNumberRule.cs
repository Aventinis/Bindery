using Bindery.Core.Text;

namespace Bindery.Text.PostProcessing;

/// <summary>
/// Removes the page number: the first or last line of a page if it holds nothing but a number
/// (<see cref="PageNumberPattern"/>). A number set much larger than the text is a chapter number and stays; so
/// does a number anywhere else on the page.
/// </summary>
internal sealed class PageNumberRule : IPageFurnitureRule
{
    /// <summary>A page number is at most this many times as tall as the body text.</summary>
    private const double MaxHeight = 1.5;

    public IReadOnlyList<RemovedLine> Apply(IReadOnlyList<PageDraft> pages)
    {
        ArgumentNullException.ThrowIfNull(pages);

        var removed = new List<RemovedLine>();

        foreach (var page in pages)
        {
            RemoveAt(page, page.Lines.Count - 1, removed);
            RemoveAt(page, 0, removed);
        }

        return removed;
    }

    private static void RemoveAt(PageDraft page, int index, List<RemovedLine> removed)
    {
        if (index < 0 || index >= page.Lines.Count)
        {
            return;
        }

        var line = page.Lines[index];

        if (!PageNumberPattern.IsPageNumber(line.Text) || line.Metrics?.Height > MaxHeight)
        {
            return;
        }

        page.Lines.RemoveAt(index);
        removed.Add(new RemovedLine(page.PageId, line.Text, RemovedLineReason.PageNumber));
    }
}
