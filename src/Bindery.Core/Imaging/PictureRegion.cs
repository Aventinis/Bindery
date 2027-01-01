namespace Bindery.Core.Imaging;

/// <summary>
/// A picture on a page – a drawing, a map, a photo – as a rectangle in fractions of the prepared page (0 = left or
/// top edge, 1 = right or bottom edge), so it fits the page however large it is prepared.
/// </summary>
/// <param name="Left">Left edge.</param>
/// <param name="Top">Top edge.</param>
/// <param name="Width">Width.</param>
/// <param name="Height">Height.</param>
public readonly record struct PictureRegion(double Left, double Top, double Width, double Height)
{
    /// <summary>Right edge.</summary>
    public double Right => Left + Width;

    /// <summary>Bottom edge.</summary>
    public double Bottom => Top + Height;

    /// <summary>Whether the point lies inside the region (edges included).</summary>
    public bool Contains(double x, double y)
    {
        return x >= Left && x <= Right && y >= Top && y <= Bottom;
    }
}
