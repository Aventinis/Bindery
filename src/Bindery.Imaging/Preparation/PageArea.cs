using SkiaSharp;

namespace Bindery.Imaging.Preparation;

/// <summary>
/// The part of a page image that becomes the prepared page: a rectangle of <paramref name="Size"/> around
/// <paramref name="Centre"/>, turned so that text lines rising to the right by <paramref name="Degrees"/>
/// run level inside it. Coordinates are pixels of the analysed page image.
/// </summary>
internal readonly record struct PageArea(SKPoint Centre, SKSize Size, double Degrees)
{
    /// <summary>Maps a point of the page image into the area: (0, 0) is its top left, <see cref="Size"/> its bottom right.</summary>
    public SKPoint ToArea(SKPoint point)
    {
        var (sin, cos) = SinCos();
        var dx = point.X - Centre.X;
        var dy = point.Y - Centre.Y;

        return new SKPoint(
            (float)((dx * cos) - (dy * sin) + (Size.Width / 2)),
            (float)((dx * sin) + (dy * cos) + (Size.Height / 2)));
    }

    /// <summary>Maps a point of the area back into the page image.</summary>
    public SKPoint FromArea(SKPoint point)
    {
        var (sin, cos) = SinCos();
        var dx = point.X - (Size.Width / 2);
        var dy = point.Y - (Size.Height / 2);

        return new SKPoint(
            (float)((dx * cos) + (dy * sin) + Centre.X),
            (float)((-dx * sin) + (dy * cos) + Centre.Y));
    }

    /// <summary>The smallest upright rectangle of the page image that holds the whole area.</summary>
    public SKRect Bounds()
    {
        SKPoint[] corners =
        [
            FromArea(new SKPoint(0, 0)),
            FromArea(new SKPoint(Size.Width, 0)),
            FromArea(new SKPoint(Size.Width, Size.Height)),
            FromArea(new SKPoint(0, Size.Height)),
        ];

        return new SKRect(
            corners.Min(corner => corner.X),
            corners.Min(corner => corner.Y),
            corners.Max(corner => corner.X),
            corners.Max(corner => corner.Y));
    }

    /// <summary>
    /// The transformation from page image pixels to the pixels of a prepared page of <paramref name="output"/>
    /// size: turn around the centre, then scale the area to the output.
    /// </summary>
    public SKMatrix ToOutput(SKSizeI output)
    {
        return ToAreaMatrix().PostConcat(SKMatrix.CreateScale(output.Width / Size.Width, output.Height / Size.Height));
    }

    /// <summary>The transformation of <see cref="ToArea"/>: from page image pixels into the area, unscaled.</summary>
    public SKMatrix ToAreaMatrix()
    {
        var matrix = SKMatrix.CreateTranslation(-Centre.X, -Centre.Y);

        // Skia turns clockwise for positive angles in y-down coordinates, which levels rising lines.
        matrix = matrix.PostConcat(SKMatrix.CreateRotationDegrees((float)Degrees));

        return matrix.PostConcat(SKMatrix.CreateTranslation(Size.Width / 2, Size.Height / 2));
    }

    private (double Sin, double Cos) SinCos()
    {
        var radians = Degrees * Math.PI / 180;

        return (Math.Sin(radians), Math.Cos(radians));
    }
}
