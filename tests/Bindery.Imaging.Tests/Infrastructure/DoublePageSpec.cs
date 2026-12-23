using SkiaSharp;

namespace Bindery.Imaging.Tests.Infrastructure;

/// <summary>
/// Describes a synthetic photo of an open book for <see cref="DoublePageImages"/>. Positions are fractions
/// of the image width or height.
/// </summary>
internal sealed record DoublePageSpec
{
    public int Width { get; init; } = 1600;

    public int Height { get; init; } = 1100;

    /// <summary>Where the fold is.</summary>
    public double GutterX { get; init; } = 0.5;

    /// <summary>How much the fold darkens the paper, in brightness levels (0 = no shadow).</summary>
    public int ShadowDepth { get; init; } = 70;

    /// <summary>Half the width of the fold's shadow.</summary>
    public double ShadowHalfWidth { get; init; } = 0.025;

    /// <summary>Blank paper between the fold and the text of each page.</summary>
    public double InnerMargin { get; init; } = 0.045;

    /// <summary>Whether the pages carry text.</summary>
    public bool HasText { get; init; } = true;

    /// <summary>Area of the image covered by the book: left, top, right, bottom.</summary>
    public SKRect Book { get; init; } = new(0.05f, 0.06f, 0.95f, 0.94f);

    public SKColor Background { get; init; } = new(70, 58, 48);

    public SKColor LeftPaper { get; init; } = new(236, 232, 222);

    public SKColor RightPaper { get; init; } = new(236, 232, 222);

    /// <summary>Amplitude of random brightness noise per pixel (0 = none).</summary>
    public int Noise { get; init; }

    public int Seed { get; init; } = 7;
}
