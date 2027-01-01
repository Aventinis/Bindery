using Bindery.Core.Ocr;
using Bindery.Imaging.Analysis;

namespace Bindery.Imaging.Pictures;

/// <summary>
/// The page divided into square cells: how much of each cell is ink, and which cells belong to a recognized line
/// of text. What is ink outside the text is a candidate for a picture.
/// </summary>
internal sealed class PictureGrid
{
    /// <summary>A line's box is widened by this share of its height, so the ascenders and descenders around it count as text.</summary>
    private const double LineMargin = 0.25;

    private readonly float[] _ink;

    private readonly bool[] _text;

    private PictureGrid(int columns, int rows, int cellSize, float[] ink, bool[] text)
    {
        Columns = columns;
        Rows = rows;
        CellSize = cellSize;
        _ink = ink;
        _text = text;
    }

    public int Columns { get; }

    public int Rows { get; }

    /// <summary>The edge of a cell in pixels of the analysed image.</summary>
    public int CellSize { get; }

    /// <summary>The share of the cell's pixels that are ink (0–1).</summary>
    public float Ink(int column, int row) => _ink[(row * Columns) + column];

    /// <summary>Whether the cell lies on a recognized line.</summary>
    public bool IsText(int column, int row) => _text[(row * Columns) + column];

    /// <summary>
    /// Divides <paramref name="ink"/> into cells of <paramref name="cellSize"/> pixels and marks the cells that
    /// <paramref name="lines"/> cover; <paramref name="scale"/> turns the lines' layout pixels into the ink mask's.
    /// </summary>
    public static PictureGrid Create(InkMask ink, IReadOnlyList<OcrLine> lines, double scale, int cellSize)
    {
        ArgumentNullException.ThrowIfNull(ink);
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(cellSize);

        var columns = Math.Max(1, ink.Width / cellSize);
        var rows = Math.Max(1, ink.Height / cellSize);
        var shares = InkShares(ink, columns, rows, cellSize);
        var text = TextCells(lines, scale, columns, rows, cellSize);

        return new PictureGrid(columns, rows, cellSize, shares, text);
    }

    private static float[] InkShares(InkMask ink, int columns, int rows, int cellSize)
    {
        var shares = new float[columns * rows];
        var pixels = cellSize * cellSize;

        for (var row = 0; row < rows; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                shares[(row * columns) + column] = (float)CountInk(ink, column * cellSize, row * cellSize, cellSize) / pixels;
            }
        }

        return shares;
    }

    private static int CountInk(InkMask ink, int left, int top, int cellSize)
    {
        var count = 0;

        for (var y = top; y < top + cellSize; y++)
        {
            for (var x = left; x < left + cellSize; x++)
            {
                if (ink[x, y])
                {
                    count++;
                }
            }
        }

        return count;
    }

    private static bool[] TextCells(IReadOnlyList<OcrLine> lines, double scale, int columns, int rows, int cellSize)
    {
        var text = new bool[columns * rows];

        foreach (var line in lines)
        {
            var margin = line.Bounds.Height * LineMargin;
            var left = Cell((line.Bounds.Left - margin) * scale, cellSize, columns);
            var right = Cell((line.Bounds.Right + margin) * scale, cellSize, columns);
            var top = Cell((line.Bounds.Top - margin) * scale, cellSize, rows);
            var bottom = Cell((line.Bounds.Bottom + margin) * scale, cellSize, rows);

            for (var row = top; row <= bottom; row++)
            {
                for (var column = left; column <= right; column++)
                {
                    text[(row * columns) + column] = true;
                }
            }
        }

        return text;
    }

    private static int Cell(double pixel, int cellSize, int count)
    {
        return Math.Clamp((int)(pixel / cellSize), 0, count - 1);
    }
}
