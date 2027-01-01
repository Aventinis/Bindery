namespace Bindery.Imaging.Pictures;

/// <summary>
/// The cells of the grid a picture may cover: the text column widened a little, without a band along the paper's
/// edge, where the prepared page may still show the background, the fold or a finger. Cells are counted from 0,
/// edges included.
/// </summary>
/// <param name="Left">Leftmost column.</param>
/// <param name="Top">Topmost row.</param>
/// <param name="Right">Rightmost column.</param>
/// <param name="Bottom">Bottom row.</param>
internal readonly record struct SearchArea(int Left, int Top, int Right, int Bottom)
{
    /// <summary>The band left out along the edge, as a share of the page's longer edge.</summary>
    internal const double EdgeBand = 0.025;

    /// <summary>A picture may reach this share of the column's width beyond either side of it.</summary>
    internal const double ColumnMargin = 0.1;

    public bool Contains(int column, int row)
    {
        return column >= Left && column <= Right && row >= Top && row <= Bottom;
    }

    /// <summary>Whether <paramref name="box"/> reaches the area's top or bottom, where the background and fingers are.</summary>
    public bool TouchesTopOrBottom(CellBox box)
    {
        return box.Top <= Top || box.Bottom >= Bottom;
    }

    /// <summary>The area of <paramref name="grid"/> for <paramref name="column"/> (layout pixels × <paramref name="scale"/> = grid pixels).</summary>
    public static SearchArea Of(PictureGrid grid, TextColumn? column, double scale)
    {
        ArgumentNullException.ThrowIfNull(grid);

        var band = (int)Math.Ceiling(EdgeBand * Math.Max(grid.Columns, grid.Rows));
        var left = band;
        var right = grid.Columns - 1 - band;

        if (column is { } text)
        {
            var margin = text.Width * ColumnMargin;
            left = Math.Max(left, (int)((text.Left - margin) * scale / grid.CellSize));
            right = Math.Min(right, (int)((text.Right + margin) * scale / grid.CellSize));
        }

        return new SearchArea(left, band, right, grid.Rows - 1 - band);
    }
}
