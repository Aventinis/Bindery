using SkiaSharp;

namespace Bindery.Imaging.Preparation;

/// <summary>
/// Draws the prepared page in one pass: the decoded part of the page, turned so that its text lines run
/// horizontally, scaled and cut to the page area. Parts of the area outside the decoded part are filled in
/// the paper's colour. Optionally the result is grayscale (one byte per pixel); turning happens in colour
/// because Skia's grayscale drawing is slower.
/// </summary>
internal static class PageStraightener
{
    /// <summary>Drawing smaller than this share of the source size builds mipmaps, so thin strokes stay.</summary>
    private const float MipmapBelowScale = 0.5f;

    /// <summary>
    /// Returns a page of <paramref name="size"/> drawn from <paramref name="source"/> with
    /// <paramref name="matrix"/> (source pixels to page pixels). The caller disposes the result.
    /// </summary>
    public static SKBitmap Render(SKBitmap source, SKMatrix matrix, SKSizeI size, SKColor paper, bool grayscale)
    {
        ArgumentNullException.ThrowIfNull(source);

        var output = new SKBitmap(new SKImageInfo(size.Width, size.Height, SKColorType.Rgba8888, SKAlphaType.Premul));

        using (var canvas = new SKCanvas(output))
        {
            canvas.Clear(paper);
            Draw(canvas, source, matrix);
        }

        return grayscale ? ToGray(output) : output;
    }

    /// <summary>
    /// Draws <paramref name="source"/> onto <paramref name="canvas"/> with <paramref name="matrix"/> (source pixels to
    /// canvas pixels), within the canvas's current clip. The canvas's matrix is left as it was.
    /// </summary>
    public static void Draw(SKCanvas canvas, SKBitmap source, SKMatrix matrix)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(source);

        using var image = SKImage.FromBitmap(source);

        canvas.Save();
        canvas.Concat(in matrix);
        canvas.DrawImage(image, 0, 0, Sampling(matrix), paint: null);
        canvas.Restore();
    }

    /// <summary>Returns the grayscale copy of <paramref name="colour"/> (one byte per pixel) and disposes <paramref name="colour"/>.</summary>
    public static SKBitmap ToGray(SKBitmap colour)
    {
        ArgumentNullException.ThrowIfNull(colour);

        using (colour)
        {
            return colour.Copy(SKColorType.Gray8)
                ?? throw new InvalidOperationException("Converting the page to grayscale failed.");
        }
    }

    private static SKSamplingOptions Sampling(SKMatrix matrix)
    {
        var scale = (float)Math.Sqrt(Math.Abs((matrix.ScaleX * matrix.ScaleY) - (matrix.SkewX * matrix.SkewY)));
        var mipmaps = scale < MipmapBelowScale ? SKMipmapMode.Linear : SKMipmapMode.None;

        return new SKSamplingOptions(SKFilterMode.Linear, mipmaps);
    }
}
