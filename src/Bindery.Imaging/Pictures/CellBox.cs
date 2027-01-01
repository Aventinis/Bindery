namespace Bindery.Imaging.Pictures;

/// <summary>
/// A group of neighbouring picture cells: the cells it spans (edges included) and how many of them hold ink.
/// </summary>
/// <param name="Left">Leftmost column.</param>
/// <param name="Top">Topmost row.</param>
/// <param name="Right">Rightmost column.</param>
/// <param name="Bottom">Bottom row.</param>
/// <param name="InkCells">The cells of the group that hold ink outside the text.</param>
internal readonly record struct CellBox(int Left, int Top, int Right, int Bottom, int InkCells)
{
    public int Columns => Right - Left + 1;

    public int Rows => Bottom - Top + 1;

    /// <summary>The share of the box's cells that hold ink.</summary>
    public double Density => (double)InkCells / (Columns * Rows);
}
