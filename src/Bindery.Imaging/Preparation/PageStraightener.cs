using SkiaSharp;

namespace Bindery.Imaging.Preparation;

/// <summary>
/// Draws the prepared page: the page area, turned so that its text lines run horizontally, with corners
/// that the rotation uncovers filled in the paper's colour, optionally in grayscale (one byte per pixel).
/// Rotation happens in colour: Skia's grayscale drawing is slower.
/// </summary>
internal static class PageStraightener
{
    /// <summary>Slants below this are not worth the blur of resampling.</summary>
    private const double MinDegrees = 0.05;

    /// <summary>
    /// Returns the area of <paramref name="page"/> turned by <paramref name="skewDegrees"/> around its centre
    /// (positive: lines that rise to the right become level). The caller disposes the result.
    /// </summary>
    public static SKBitmap Render(SKBitmap page, SKRectI area, double skewDegrees, SKColor paper, bool grayscale)
    {
        ArgumentNullException.ThrowIfNull(page);

        var output = new SKBitmap(new SKImageInfo(area.Width, area.Height, page.ColorType, page.AlphaType));

        using (var image = SKImage.FromBitmap(page))
        using (var canvas = new SKCanvas(output))
        {
            Draw(canvas, image, area, skewDegrees, paper);
        }

        return grayscale ? ToGray(output) : output;
    }

    private static void Draw(SKCanvas canvas, SKImage image, SKRectI area, double skewDegrees, SKColor paper)
    {
        canvas.Clear(paper);

        // Skia rotates clockwise for positive angles in y-down coordinates, which levels rising lines.
        canvas.Translate(area.Width / 2f, area.Height / 2f);

        if (Math.Abs(skewDegrees) >= MinDegrees)
        {
            canvas.RotateDegrees((float)skewDegrees);
        }

        canvas.Translate(-area.MidX, -area.MidY);

        var sampling = new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None);
        canvas.DrawImage(image, 0, 0, sampling, paint: null);
    }

    private static SKBitmap ToGray(SKBitmap colour)
    {
        using (colour)
        {
            return colour.Copy(SKColorType.Gray8)
                ?? throw new InvalidOperationException("Converting the page to grayscale failed.");
        }
    }
}
