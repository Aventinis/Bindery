using SkiaSharp;

namespace Bindery.Imaging.Tests.Infrastructure;

/// <summary>
/// Describes a synthetic photo of a single page for <see cref="PageImages"/>. Positions are fractions of the
/// image width or height.
/// </summary>
internal sealed record PageSpec
{
    public int Width { get; init; } = 1200;

    public int Height { get; init; } = 1600;

    /// <summary>Area of the photo covered by the paper before it is turned: left, top, right, bottom.</summary>
    public SKRect Paper { get; init; } = new(0.1f, 0.08f, 0.9f, 0.92f);

    /// <summary>How far the page is turned; positive when the lines rise to the right.</summary>
    public double SkewDegrees { get; init; }

    public PageContent Content { get; init; } = PageContent.Text;

    public SKColor Background { get; init; } = new(70, 58, 48);

    /// <summary>Colour of a knitted pattern (squares and diagonal stripes) on the background; none if null.</summary>
    public SKColor? PatternColor { get; init; }

    public SKColor PaperColor { get; init; } = new(236, 232, 222);

    /// <summary>Colour of the text, or of the picture.</summary>
    public SKColor InkColor { get; init; } = new(35, 32, 30);

    /// <summary>Brightness at the photo's left edge relative to its right edge (1 = even light), fading linearly.</summary>
    public double LeftLight { get; init; } = 1;

    public int Seed { get; init; } = 11;
}
