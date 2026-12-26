using Bindery.Imaging.Analysis;
using SkiaSharp;

namespace Bindery.Imaging.Preparation;

/// <summary>
/// The cells of a page that hold text: paper cells with ink next to other such cells. Lines of text form
/// rows of them; single specks of ink and ink off the paper do not count.
/// </summary>
internal sealed class TextCells
{
    /// <summary>A cell holds ink if at least this share of its pixels is ink.</summary>
    private const double MinInkShare = 0.03;

    private readonly bool[] _text;

    private TextCells(int columns, int rows, int cellSize, bool[] text)
    {
        Columns = columns;
        Rows = rows;
        CellSize = cellSize;
        _text = text;
        Bounds = Measure(text, columns, rows, cellSize);
    }

    public int Columns { get; }

    public int Rows { get; }

    public int CellSize { get; }

    /// <summary>The smallest rectangle of the page image holding all text cells; empty without text.</summary>
    public SKRectI Bounds { get; }

    /// <summary>The smallest rectangle holding the text cells inside <paramref name="area"/>; empty if there are none.</summary>
    public SKRectI BoundsWithin(SKRect area)
    {
        var inside = new bool[_text.Length];

        for (var index = 0; index < _text.Length; index++)
        {
            var centre = new SKPoint(((index % Columns) + 0.5f) * CellSize, ((index / Columns) + 0.5f) * CellSize);
            inside[index] = _text[index] && area.Contains(centre);
        }

        return Measure(inside, Columns, Rows, CellSize);
    }

    public bool this[int column, int row] => _text[(row * Columns) + column];

    public static TextCells Find(PaperMask paper, InkMask ink)
    {
        ArgumentNullException.ThrowIfNull(paper);
        ArgumentNullException.ThrowIfNull(ink);

        var inked = InkedCells(paper, ink);
        var text = new bool[inked.Length];

        for (var row = 0; row < paper.Rows; row++)
        {
            for (var column = 0; column < paper.Columns; column++)
            {
                var index = (row * paper.Columns) + column;
                text[index] = inked[index] && HasInkedNeighbour(inked, paper.Columns, paper.Rows, column, row);
            }
        }

        return new TextCells(paper.Columns, paper.Rows, paper.CellSize, text);
    }

    private static bool[] InkedCells(PaperMask paper, InkMask ink)
    {
        var counts = new int[paper.Columns * paper.Rows];

        for (var y = 0; y < Math.Min(ink.Height, paper.Rows * paper.CellSize); y++)
        {
            for (var x = 0; x < Math.Min(ink.Width, paper.Columns * paper.CellSize); x++)
            {
                if (ink[x, y])
                {
                    counts[((y / paper.CellSize) * paper.Columns) + (x / paper.CellSize)]++;
                }
            }
        }

        var minCount = MinInkShare * paper.CellSize * paper.CellSize;
        var inked = new bool[counts.Length];

        for (var index = 0; index < counts.Length; index++)
        {
            inked[index] = counts[index] >= minCount && paper[index % paper.Columns, index / paper.Columns];
        }

        return inked;
    }

    private static bool HasInkedNeighbour(bool[] inked, int columns, int rows, int column, int row)
    {
        for (var dy = -1; dy <= 1; dy++)
        {
            for (var dx = -1; dx <= 1; dx++)
            {
                var x = column + dx;
                var y = row + dy;
                var isNeighbour = (dx != 0 || dy != 0) && x >= 0 && y >= 0 && x < columns && y < rows;

                if (isNeighbour && inked[(y * columns) + x])
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static SKRectI Measure(bool[] text, int columns, int rows, int cellSize)
    {
        var left = columns;
        var top = rows;
        var right = -1;
        var bottom = -1;

        for (var index = 0; index < text.Length; index++)
        {
            if (text[index])
            {
                left = Math.Min(left, index % columns);
                right = Math.Max(right, index % columns);
                top = Math.Min(top, index / columns);
                bottom = Math.Max(bottom, index / columns);
            }
        }

        return right < 0
            ? SKRectI.Empty
            : new SKRectI(left * cellSize, top * cellSize, (right + 1) * cellSize, (bottom + 1) * cellSize);
    }
}
