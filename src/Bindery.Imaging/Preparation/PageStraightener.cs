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

        using (var image = SKImage.FromBitmap(source))
        using (var canvas = new SKCanvas(output))
        {
            canvas.Clear(paper);
            canvas.SetMatrix(matrix);
            canvas.DrawImage(image, 0, 0, Sampling(matrix), paint: null);
        }

        return grayscale ? ToGray(output) : output;
    }

    private static SKSamplingOptions Sampling(SKMatrix matrix)
    {
        var scale = (float)Math.Sqrt(Math.Abs((matrix.ScaleX * matrix.ScaleY) - (matrix.SkewX * matrix.SkewY)));
        var mipmaps = scale < MipmapBelowScale ? SKMipmapMode.Linear : SKMipmapMode.None;

        return new SKSamplingOptions(SKFilterMode.Linear, mipmaps);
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
