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

    /// <summary>Blank paper between the fold and the text of the right page, if it differs from the left one.</summary>
    public double? RightInnerMargin { get; init; }

    /// <summary>How much darker the crease (a narrow line on the fold) is than the paper, in brightness levels.</summary>
    public int CreaseDepth { get; init; }

    /// <summary>Width of the crease in pixels.</summary>
    public int CreaseWidth { get; init; } = 3;

    /// <summary>Rotation of the whole book around the photo's centre, in degrees (clockwise).</summary>
    public double TiltDegrees { get; init; }

    /// <summary>Whether the pages carry text.</summary>
    public bool HasText { get; init; } = true;

    /// <summary>Whether the left page stays blank (e.g. the page before a chapter opening).</summary>
    public bool LeftPageBlank { get; init; }

    /// <summary>Size of the "words" relative to the default (smaller print or a photo from further away).</summary>
    public double TextScale { get; init; } = 1;

    public SKColor Ink { get; init; } = new(35, 32, 30);

    /// <summary>Whether a line drawing (wavy strokes) crosses the fold in the upper part of the book.</summary>
    public bool HasDrawing { get; init; }

    /// <summary>Whether a finger covers the fold in the lower part of the book.</summary>
    public bool HasFinger { get; init; }

    /// <summary>Area of the image covered by the book: left, top, right, bottom.</summary>
    public SKRect Book { get; init; } = new(0.05f, 0.06f, 0.95f, 0.94f);

    public SKColor Background { get; init; } = new(70, 58, 48);

    public SKColor LeftPaper { get; init; } = new(236, 232, 222);

    public SKColor RightPaper { get; init; } = new(236, 232, 222);

    /// <summary>Amplitude of random brightness noise per pixel (0 = none).</summary>
    public int Noise { get; init; }

    public int Seed { get; init; } = 7;
}
