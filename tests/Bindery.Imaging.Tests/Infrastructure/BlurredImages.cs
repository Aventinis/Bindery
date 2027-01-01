using SkiaSharp;

namespace Bindery.Imaging.Tests.Infrastructure;

/// <summary>
/// Blurs test photos like a camera out of focus (the same amount both ways) or shaken (along one axis only).
/// </summary>
internal static class BlurredImages
{
    /// <summary>
    /// Returns a copy of <paramref name="source"/> with the columns from <paramref name="left"/> to
    /// <paramref name="right"/> (fractions of the width) blurred with a Gaussian of the given sigmas. The caller
    /// disposes the copy.
    /// </summary>
    public static SKBitmap Blur(SKBitmap source, float sigmaX, float sigmaY, double left = 0, double right = 1)
    {
        ArgumentNullException.ThrowIfNull(source);

        var result = source.Copy();
        using var canvas = new SKCanvas(result);
        using var image = SKImage.FromBitmap(source);
        using var paint = new SKPaint { ImageFilter = SKImageFilter.CreateBlur(sigmaX, sigmaY, SKShaderTileMode.Clamp) };

        canvas.ClipRect(new SKRect((float)(left * source.Width), 0, (float)(right * source.Width), source.Height));
        canvas.DrawImage(image, 0, 0, new SKSamplingOptions(SKFilterMode.Linear), paint);

        return result;
    }
}
