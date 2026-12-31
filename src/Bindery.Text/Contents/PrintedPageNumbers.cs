using Bindery.Core.Text;

namespace Bindery.Text.Contents;

/// <summary>
/// The page numbers printed in a book: read from the page numbers the book text left out as page furniture.
/// A page without one – a chapter opening, a page left out of the book text – takes its number from its
/// neighbours: from both if they lie within <see cref="MaxDistance"/> pages and agree with each other, else from
/// the page right before or after it.
/// </summary>
internal static class PrintedPageNumbers
{
    /// <summary>A neighbour this many pages away still tells a page's number.</summary>
    public const int MaxDistance = 2;

    /// <summary>Returns the printed number of every page whose number is printed or follows from its neighbours.</summary>
    public static Dictionary<Guid, int> Of(IReadOnlyList<Guid> pageOrder, IReadOnlyList<RemovedLine> removedLines)
    {
        ArgumentNullException.ThrowIfNull(pageOrder);
        ArgumentNullException.ThrowIfNull(removedLines);

        var printed = Printed(removedLines);
        var known = pageOrder.Select(page => printed.TryGetValue(page, out var number) ? number : (int?)null).ToArray();
        var numbers = new Dictionary<Guid, int>();

        for (var index = 0; index < pageOrder.Count; index++)
        {
            if ((known[index] ?? Inferred(known, index)) is { } number)
            {
                numbers[pageOrder[index]] = number;
            }
        }

        return numbers;
    }

    /// <summary>The first page number left out of each page.</summary>
    private static Dictionary<Guid, int> Printed(IReadOnlyList<RemovedLine> removedLines)
    {
        var printed = new Dictionary<Guid, int>();

        foreach (var line in removedLines.Where(line => line.Reason == RemovedLineReason.PageNumber))
        {
            if (!printed.ContainsKey(line.PageId) && PrintedNumber.TryParse(line.Text, out var number))
            {
                printed[line.PageId] = number;
            }
        }

        return printed;
    }

    private static int? Inferred(int?[] known, int index)
    {
        var before = Nearest(known, index, -1);
        var after = Nearest(known, index, 1);

        if (before is { } previous && after is { } next)
        {
            var agree = next.Number - previous.Number == next.Index - previous.Index;

            return agree ? previous.Number + (index - previous.Index) : null;
        }

        if (before is { } adjacentBefore && adjacentBefore.Index == index - 1)
        {
            return adjacentBefore.Number + 1;
        }

        if (after is { } adjacentAfter && adjacentAfter.Index == index + 1)
        {
            return adjacentAfter.Number - 1;
        }

        return null;
    }

    /// <summary>The nearest page with a printed number in <paramref name="direction"/>, if close enough.</summary>
    private static PagePosition? Nearest(int?[] known, int index, int direction)
    {
        for (var distance = 1; distance <= MaxDistance; distance++)
        {
            var other = index + (direction * distance);

            if (other < 0 || other >= known.Length)
            {
                return null;
            }

            if (known[other] is { } number)
            {
                return new PagePosition(other, number);
            }
        }

        return null;
    }

    /// <summary>A page's place in the book and its printed number.</summary>
    private readonly record struct PagePosition(int Index, int Number);
}
