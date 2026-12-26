using SkiaSharp;

namespace Bindery.Imaging.Preparation;

/// <summary>
/// Removes text of the facing page from the text cells of a page: a strip of the other page often shows at
/// the side, its lines cut by the edge of the image and set apart from the page's own text by the gutter
/// and the margins. Text that the image edge does not cut, such as the page numbers of a table of contents,
/// stays even when a wide gap separates it.
/// </summary>
internal static class FacingPageText
{
    /// <summary>Text columns this many cells apart belong to separate blocks; words are about one cell apart.</summary>
    private const int MinGapCells = 3;

    /// <summary>A block whose cells come this close to the left or right edge of the image (in cells) is cut by it.</summary>
    private const double BorderCells = 1.5;

    /// <summary>Returns the text cells (centres in the turned frame) without blocks of a facing page.</summary>
    public static List<SKPoint> Remove(List<SKPoint> cells, TurnedFrame frame, int imageWidth, int cellSize)
    {
        ArgumentNullException.ThrowIfNull(cells);

        var blocks = Blocks(cells, cellSize);

        if (blocks.Count < 2)
        {
            return cells;
        }

        var main = blocks.MaxBy(block => block.Count)!;
        var border = (float)(BorderCells * cellSize);
        var kept = new List<SKPoint>();

        foreach (var block in blocks)
        {
            var isCut = block.Any(cell => IsAtSide(frame.TurnBack(cell), imageWidth, border));

            if (block == main || !isCut)
            {
                kept.AddRange(block);
            }
        }

        return kept;
    }

    /// <summary>The cells grouped into blocks of columns that are separated by empty columns.</summary>
    private static List<List<SKPoint>> Blocks(List<SKPoint> cells, int cellSize)
    {
        var blocks = new List<List<SKPoint>>();
        var previousColumn = int.MinValue;

        foreach (var cell in cells.OrderBy(cell => cell.X))
        {
            var column = (int)Math.Floor(cell.X / cellSize);

            if (blocks.Count == 0 || column - previousColumn > MinGapCells)
            {
                blocks.Add([]);
            }

            blocks[^1].Add(cell);
            previousColumn = column;
        }

        return blocks;
    }

    private static bool IsAtSide(SKPoint point, int imageWidth, float border)
    {
        return point.X <= border || point.X >= imageWidth - border;
    }
}
