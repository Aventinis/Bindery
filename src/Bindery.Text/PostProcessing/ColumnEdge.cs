namespace Bindery.Text.PostProcessing;

/// <summary>One edge of a column: its horizontal position at every height, in pixels.</summary>
/// <param name="X">The position at <paramref name="Y"/>.</param>
/// <param name="Y">The height the position was measured at.</param>
/// <param name="Slope">How far the edge moves right per pixel downwards.</param>
internal readonly record struct ColumnEdge(double X, double Y, double Slope)
{
    public static ColumnEdge Upright(double x)
    {
        return new ColumnEdge(x, 0, 0);
    }

    /// <summary>The edge through two points; upright if they lie at the same height.</summary>
    public static ColumnEdge Through(double upperY, double upperX, double lowerY, double lowerX)
    {
        var height = lowerY - upperY;

        return height <= 0 ? Upright((upperX + lowerX) / 2) : new ColumnEdge(upperX, upperY, (lowerX - upperX) / height);
    }

    /// <summary>The edge's position at height <paramref name="y"/>.</summary>
    public double At(double y)
    {
        return X + (Slope * (y - Y));
    }
}
