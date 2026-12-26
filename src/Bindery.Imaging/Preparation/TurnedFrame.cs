using SkiaSharp;

namespace Bindery.Imaging.Preparation;

/// <summary>
/// The page image turned around its centre so that text lines rising to the right by a given angle run
/// level. Rectangles found in this frame become <see cref="PageArea"/>s of the page image.
/// </summary>
internal readonly struct TurnedFrame
{
    private readonly SKPoint _centre;
    private readonly double _degrees;
    private readonly double _sin;
    private readonly double _cos;

    public TurnedFrame(int width, int height, double degrees)
    {
        _centre = new SKPoint(width / 2f, height / 2f);
        _degrees = degrees;

        var radians = degrees * Math.PI / 180;
        _sin = Math.Sin(radians);
        _cos = Math.Cos(radians);
    }

    /// <summary>Maps a point of the page image into the turned frame (same centre, levelled lines).</summary>
    public SKPoint Turn(SKPoint point)
    {
        var dx = point.X - _centre.X;
        var dy = point.Y - _centre.Y;

        return new SKPoint(
            (float)((dx * _cos) - (dy * _sin) + _centre.X),
            (float)((dx * _sin) + (dy * _cos) + _centre.Y));
    }

    /// <summary>Maps a point of the turned frame back into the page image.</summary>
    public SKPoint TurnBack(SKPoint point)
    {
        var dx = point.X - _centre.X;
        var dy = point.Y - _centre.Y;

        return new SKPoint(
            (float)((dx * _cos) + (dy * _sin) + _centre.X),
            (float)((-dx * _sin) + (dy * _cos) + _centre.Y));
    }

    /// <summary>The bounds, in the turned frame, of a rectangle of the page image.</summary>
    public SKRect Bounds(SKRect rect)
    {
        SKPoint[] corners =
        [
            Turn(new SKPoint(rect.Left, rect.Top)),
            Turn(new SKPoint(rect.Right, rect.Top)),
            Turn(new SKPoint(rect.Right, rect.Bottom)),
            Turn(new SKPoint(rect.Left, rect.Bottom)),
        ];

        return new SKRect(
            corners.Min(corner => corner.X),
            corners.Min(corner => corner.Y),
            corners.Max(corner => corner.X),
            corners.Max(corner => corner.Y));
    }

    /// <summary>The page area that a rectangle of the turned frame covers.</summary>
    public PageArea Area(SKRect turned)
    {
        var centre = TurnBack(new SKPoint(turned.MidX, turned.MidY));

        return new PageArea(centre, new SKSize(turned.Width, turned.Height), _degrees);
    }
}
