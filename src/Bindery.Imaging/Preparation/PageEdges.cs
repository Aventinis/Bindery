using SkiaSharp;

namespace Bindery.Imaging.Preparation;

/// <summary>
/// Measures the edges of the page in the turned frame (text lines level). Every column is followed from the
/// middle of the page upwards and downwards, every row to the left and right, until the paper ends or the
/// brightness jumps between two paper cells: there two areas meet that were only connected elsewhere, like a
/// light blanket or a cloth in the page's colour reached around the page's corner. Each edge is the median
/// of where its columns or rows end, so strips of background that touch only part of the page do not move it.
/// </summary>
internal static class PageEdges
{
    /// <summary>
    /// A brightness jump between neighbouring paper cells larger than this ends the page. Light and shadow
    /// across the page jump less; a cloth in the paper's colour next to the page jumps more.
    /// </summary>
    private const double MaxJump = 0.3;

    /// <summary>Returns the page's bounds in the turned frame; empty if the middle of the page is no paper.</summary>
    public static SKRect Measure(PaperMask paper, TurnedFrame frame)
    {
        ArgumentNullException.ThrowIfNull(paper);

        var step = paper.CellSize;
        var bounds = frame.Bounds(new SKRect(0, 0, paper.Width, paper.Height));
        var centre = frame.Turn(new SKPoint(paper.Width / 2f, paper.Height / 2f));
        var tops = new List<float>();
        var bottoms = new List<float>();
        var lefts = new List<float>();
        var rights = new List<float>();

        for (var x = bounds.Left + (step / 2f); x < bounds.Right; x += step)
        {
            AddEnds(paper, frame, new SKPoint(x, centre.Y), new SKPoint(0, -step), tops);
            AddEnds(paper, frame, new SKPoint(x, centre.Y), new SKPoint(0, step), bottoms);
        }

        for (var y = bounds.Top + (step / 2f); y < bounds.Bottom; y += step)
        {
            AddEnds(paper, frame, new SKPoint(centre.X, y), new SKPoint(-step, 0), lefts);
            AddEnds(paper, frame, new SKPoint(centre.X, y), new SKPoint(step, 0), rights);
        }

        if (tops.Count == 0 || lefts.Count == 0)
        {
            return SKRect.Empty;
        }

        return new SKRect(Median(lefts), Median(tops), Median(rights), Median(bottoms));
    }

    /// <summary>
    /// Walks from <paramref name="start"/> by <paramref name="step"/> while on paper and adds the last position
    /// on paper (along the walk's axis); adds nothing if the start is no paper.
    /// </summary>
    private static void AddEnds(PaperMask paper, TurnedFrame frame, SKPoint start, SKPoint step, List<float> ends)
    {
        if (!TryCell(paper, frame, start, out var cell))
        {
            return;
        }

        var position = start;
        var lastGrown = paper.IsGrown(cell.Column, cell.Row) ? cell : ((int Column, int Row)?)null;

        while (true)
        {
            var next = new SKPoint(position.X + step.X, position.Y + step.Y);

            if (!TryCell(paper, frame, next, out cell))
            {
                break;
            }

            if (paper.IsGrown(cell.Column, cell.Row))
            {
                if (lastGrown is { } previous && IsJump(paper, previous, cell))
                {
                    break;
                }

                lastGrown = cell;
            }

            position = next;
        }

        // The last position is the middle of a cell on paper; the paper reaches half a step further.
        ends.Add(step.X == 0 ? position.Y + (step.Y / 2) : position.X + (step.X / 2));
    }

    private static bool IsJump(PaperMask paper, (int Column, int Row) from, (int Column, int Row) to)
    {
        return Math.Abs(paper.Level(from.Column, from.Row) - paper.Level(to.Column, to.Row)) > MaxJump;
    }

    /// <summary>The paper cell under a point of the turned frame; false outside the image or off the paper.</summary>
    private static bool TryCell(PaperMask paper, TurnedFrame frame, SKPoint turned, out (int Column, int Row) cell)
    {
        var point = frame.TurnBack(turned);
        var column = (int)Math.Floor(point.X / paper.CellSize);
        var row = (int)Math.Floor(point.Y / paper.CellSize);
        cell = (column, row);

        return column >= 0 && row >= 0 && column < paper.Columns && row < paper.Rows && paper[column, row];
    }

    private static float Median(List<float> values)
    {
        values.Sort();

        return values[values.Count / 2];
    }
}
