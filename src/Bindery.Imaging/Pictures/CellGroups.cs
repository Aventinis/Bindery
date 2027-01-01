namespace Bindery.Imaging.Pictures;

/// <summary>
/// Groups the ink cells outside the text into boxes. A drawing is full of small gaps – white areas, labels, lines
/// read into it – so the cells are first closed: grown by a few cells and shrunk again, which joins what lies close
/// together without growing the group.
/// </summary>
internal static class CellGroups
{
    /// <summary>The groups of <paramref name="cells"/> (a grid of <paramref name="columns"/> × <paramref name="rows"/>).</summary>
    public static List<CellBox> Find(bool[] cells, int columns, int rows, int closing)
    {
        ArgumentNullException.ThrowIfNull(cells);
        ArgumentOutOfRangeException.ThrowIfNegative(closing);

        var closed = Close(cells, columns, rows, closing);
        var seen = new bool[cells.Length];
        var groups = new List<CellBox>();

        for (var index = 0; index < cells.Length; index++)
        {
            if (closed[index] && !seen[index])
            {
                groups.Add(Flood(closed, cells, seen, columns, index));
            }
        }

        return groups;
    }

    private static CellBox Flood(bool[] closed, bool[] cells, bool[] seen, int columns, int start)
    {
        var rows = closed.Length / columns;
        var pending = new Stack<int>();
        var (left, top, right, bottom, ink) = (int.MaxValue, int.MaxValue, int.MinValue, int.MinValue, 0);

        seen[start] = true;
        pending.Push(start);

        while (pending.Count > 0)
        {
            var index = pending.Pop();
            var (column, row) = (index % columns, index / columns);

            left = Math.Min(left, column);
            right = Math.Max(right, column);
            top = Math.Min(top, row);
            bottom = Math.Max(bottom, row);
            ink += cells[index] ? 1 : 0;

            Visit(column - 1, row);
            Visit(column + 1, row);
            Visit(column, row - 1);
            Visit(column, row + 1);
        }

        return new CellBox(left, top, right, bottom, ink);

        void Visit(int column, int row)
        {
            if (column < 0 || row < 0 || column >= columns || row >= rows)
            {
                return;
            }

            var index = (row * columns) + column;

            if (closed[index] && !seen[index])
            {
                seen[index] = true;
                pending.Push(index);
            }
        }
    }

    /// <summary>
    /// Fills gaps of up to twice <paramref name="radius"/> cells: grows the set cells and shrinks them back, on a grid
    /// padded by <paramref name="radius"/>, so the edge neither wears a group away nor draws it out to the edge.
    /// </summary>
    private static bool[] Close(bool[] cells, int columns, int rows, int radius)
    {
        var paddedColumns = columns + (2 * radius);
        var paddedRows = rows + (2 * radius);
        var padded = new bool[paddedColumns * paddedRows];

        for (var row = 0; row < rows; row++)
        {
            Array.Copy(cells, row * columns, padded, ((row + radius) * paddedColumns) + radius, columns);
        }

        var closed = Shrink(Grow(padded, paddedColumns, paddedRows, radius), paddedColumns, paddedRows, radius);
        var result = new bool[cells.Length];

        for (var row = 0; row < rows; row++)
        {
            Array.Copy(closed, ((row + radius) * paddedColumns) + radius, result, row * columns, columns);
        }

        return result;
    }

    /// <summary>Sets every cell within <paramref name="radius"/> cells (a square) of a set one.</summary>
    private static bool[] Grow(bool[] cells, int columns, int rows, int radius)
    {
        return Apply(cells, columns, rows, radius, any: true);
    }

    /// <summary>Keeps only the cells whose square of <paramref name="radius"/> cells is set entirely.</summary>
    private static bool[] Shrink(bool[] cells, int columns, int rows, int radius)
    {
        return Apply(cells, columns, rows, radius, any: false);
    }

    private static bool[] Apply(bool[] cells, int columns, int rows, int radius, bool any)
    {
        var result = new bool[cells.Length];

        for (var row = 0; row < rows; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                result[(row * columns) + column] = Square(cells, columns, rows, column, row, radius, any);
            }
        }

        return result;
    }

    /// <summary>Whether any (or every) cell of the square around the cell is set; outside the grid counts as not set.</summary>
    private static bool Square(bool[] cells, int columns, int rows, int column, int row, int radius, bool any)
    {
        for (var y = row - radius; y <= row + radius; y++)
        {
            for (var x = column - radius; x <= column + radius; x++)
            {
                var inside = x >= 0 && y >= 0 && x < columns && y < rows;
                var set = inside && cells[(y * columns) + x];

                if (set == any)
                {
                    return any;
                }
            }
        }

        return !any;
    }
}
