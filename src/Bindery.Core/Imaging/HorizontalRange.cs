namespace Bindery.Core.Imaging;

/// <summary>
/// A vertical strip of an image, from <paramref name="Left"/> to <paramref name="Right"/> as fractions of the
/// upright image's width (0 = left edge, 1 = right edge).
/// </summary>
public sealed record HorizontalRange
{
    /// <summary>The whole width of the image.</summary>
    public static readonly HorizontalRange Whole = new(0, 1);

    /// <exception cref="ArgumentOutOfRangeException">
    /// The edges lie outside 0–1 or <paramref name="left"/> is not left of <paramref name="right"/>.
    /// </exception>
    public HorizontalRange(double left, double right)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(left, 0);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(right, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(left, right);

        Left = left;
        Right = right;
    }

    public double Left { get; }

    public double Right { get; }

    /// <summary>Width of the strip as a fraction of the image's width.</summary>
    public double Width => Right - Left;
}
