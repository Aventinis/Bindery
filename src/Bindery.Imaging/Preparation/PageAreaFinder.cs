using SkiaSharp;

namespace Bindery.Imaging.Preparation;

/// <summary>
/// Finds the area of the prepared page: the rectangle, turned to level the text lines, that holds the page.
/// Its edges come from <see cref="PageEdges"/>. Text is never cut: text cells within the edges, and text lines
/// close to them, are always inside, also where a corner of a keystoned page reaches past the median edge.
/// Past the edges only level lines count, so the pattern of a cloth next to the page does not. On a page with text the
/// area reaches at most a small margin past the text, so background that passes for paper next to the page
/// (a light blanket, a grey cloth) stays out; only empty paper is lost. Without a page, the whole image is
/// turned into the area.
/// </summary>
internal static class PageAreaFinder
{
    /// <summary>Text this far outside the edges (share of the page's size) still belongs to the page.</summary>
    private const double TextMargin = 0.06;

    /// <summary>A text cell lies on a line if this many text cells (itself included) share its row nearby.</summary>
    private const int MinLineCells = 4;

    /// <summary>How far along the row (in cells) the cells of a line are looked for.</summary>
    private const double LineReach = 3.5;

    /// <summary>The area reaches at most this far past the text, as a share of the page's size.</summary>
    private const double TextPadding = 0.04;

    /// <summary>An area smaller than this share of the image is a misdetection; the whole image is taken.</summary>
    private const double MinAreaShare = 0.15;

    /// <summary>Returns the area for text lines that rise to the right by <paramref name="degrees"/>.</summary>
    public static PageArea Find(PaperMask paper, TextCells text, double degrees)
    {
        ArgumentNullException.ThrowIfNull(paper);
        ArgumentNullException.ThrowIfNull(text);

        var frame = new TurnedFrame(paper.Width, paper.Height, degrees);
        var whole = frame.Area(frame.Bounds(new SKRect(0, 0, paper.Width, paper.Height)));

        if (!paper.IsFound)
        {
            return whole;
        }

        var edges = PageEdges.Measure(paper, frame);

        if (edges.IsEmpty)
        {
            return whole;
        }

        var reach = SKRect.Inflate(edges, (float)(edges.Width * TextMargin), (float)(edges.Height * TextMargin));
        var near = TextPoints(text, frame).Where(reach.Contains).ToList();
        var kept = FacingPageText.Remove(Kept(near, edges, paper.CellSize), frame, paper.Width, paper.CellSize);
        var area = frame.Area(AroundText(edges, kept, paper.CellSize));
        var isPlausible = area.Size.Width * area.Size.Height >= MinAreaShare * paper.Width * paper.Height;

        return isPlausible ? area : whole;
    }

    /// <summary>The centres of the text cells in the turned frame.</summary>
    private static List<SKPoint> TextPoints(TextCells text, TurnedFrame frame)
    {
        var points = new List<SKPoint>();

        for (var row = 0; row < text.Rows; row++)
        {
            for (var column = 0; column < text.Columns; column++)
            {
                if (text[column, row])
                {
                    points.Add(frame.Turn(CellCentre(text.CellSize, column, row)));
                }
            }
        }

        return points;
    }

    /// <summary>
    /// The text cells that belong to the page: every cell within its edges (a page number stands alone), and
    /// past the edges only cells on level lines in the turned frame. Words and lines are rows of cells, while
    /// the pattern of a cloth or the edge of the page block run at other angles.
    /// </summary>
    private static List<SKPoint> Kept(List<SKPoint> cells, SKRect edges, int cellSize)
    {
        var rows = cells.GroupBy(cell => RowOf(cell, cellSize)).ToDictionary(row => row.Key, row => row.ToList());
        var reach = (float)(LineReach * cellSize);
        var kept = new List<SKPoint>();

        foreach (var cell in cells)
        {
            var neighbours = rows[RowOf(cell, cellSize)].Count(other => Math.Abs(other.X - cell.X) <= reach);

            if (edges.Contains(cell) || neighbours >= MinLineCells)
            {
                kept.Add(cell);
            }
        }

        return kept;
    }

    private static int RowOf(SKPoint cell, int cellSize)
    {
        return (int)Math.Round(cell.Y / cellSize);
    }

    /// <summary>
    /// The page's edges grown to hold every text cell, but no further than a margin past the text. The text
    /// cells' centres lie half a cell inside the text.
    /// </summary>
    private static SKRect AroundText(SKRect edges, List<SKPoint> text, int cellSize)
    {
        if (text.Count == 0)
        {
            return edges;
        }

        var half = cellSize / 2f;
        var bounds = new SKRect(
            text.Min(point => point.X) - half,
            text.Min(point => point.Y) - half,
            text.Max(point => point.X) + half,
            text.Max(point => point.Y) + half);
        var margin = SKRect.Inflate(bounds, (float)(edges.Width * TextPadding), (float)(edges.Height * TextPadding));

        return SKRect.Intersect(SKRect.Union(edges, bounds), margin);
    }

    private static SKPoint CellCentre(int cellSize, int column, int row)
    {
        return new SKPoint((column + 0.5f) * cellSize, (row + 0.5f) * cellSize);
    }
}
