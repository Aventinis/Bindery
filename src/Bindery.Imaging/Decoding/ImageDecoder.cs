using SkiaSharp;

namespace Bindery.Imaging.Decoding;

/// <summary>
/// Decodes images downscaled and upright (EXIF orientation applied). JPEG photos are decoded at 1/2, 1/4
/// or 1/8 of their size directly, so the full-resolution bitmap is never allocated.
/// </summary>
internal static class ImageDecoder
{
    /// <summary>
    /// Decodes the image at <paramref name="path"/> so its longer edge is at most <paramref name="maxEdge"/>
    /// pixels (never enlarged) and turns it upright. The caller disposes the bitmap.
    /// </summary>
    /// <exception cref="FileNotFoundException">The file does not exist.</exception>
    /// <exception cref="InvalidDataException">The file is not a readable image.</exception>
    public static SKBitmap DecodeUpright(string path, int maxEdge, CancellationToken cancellationToken)
    {
        using var codec = OpenCodec(path);
        var target = GetTargetSize(codec.Info.Size, maxEdge);

        using var decoded = DecodeDownscaled(codec, target);
        cancellationToken.ThrowIfCancellationRequested();

        using var resized = Resize(decoded, target);
        cancellationToken.ThrowIfCancellationRequested();

        return ApplyOrientation(resized, codec.EncodedOrigin);
    }

    /// <summary>Size of the image before orientation, keeping the aspect ratio; never enlarged.</summary>
    internal static SKSizeI GetTargetSize(SKSizeI source, int maxEdge)
    {
        var longerEdge = Math.Max(source.Width, source.Height);

        if (longerEdge <= maxEdge)
        {
            return source;
        }

        var scale = (double)maxEdge / longerEdge;
        var width = Math.Max(1, (int)Math.Round(source.Width * scale));
        var height = Math.Max(1, (int)Math.Round(source.Height * scale));

        return new SKSizeI(width, height);
    }

    /// <summary>Opens the image for decoding. The caller disposes the codec.</summary>
    /// <exception cref="FileNotFoundException">The file does not exist.</exception>
    /// <exception cref="InvalidDataException">The file is not a readable image.</exception>
    internal static SKCodec OpenCodec(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("The image does not exist.", path);
        }

        return SKCodec.Create(path)
            ?? throw new InvalidDataException($"'{path}' is not a readable image.");
    }

    private static SKBitmap DecodeDownscaled(SKCodec codec, SKSizeI target)
    {
        var scale = (float)target.Width / codec.Info.Width;
        var decodeSize = codec.GetScaledDimensions(scale);
        var info = new SKImageInfo(decodeSize.Width, decodeSize.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
        var bitmap = new SKBitmap(info);
        var result = codec.GetPixels(info, bitmap.GetPixels());

        if (result is not (SKCodecResult.Success or SKCodecResult.IncompleteInput))
        {
            bitmap.Dispose();
            throw new InvalidDataException($"Decoding the image failed: {result}.");
        }

        return bitmap;
    }

    /// <summary>Scales the bitmap to exactly <paramref name="target"/>. The caller disposes the result.</summary>
    internal static SKBitmap Resize(SKBitmap source, SKSizeI target)
    {
        var info = new SKImageInfo(target.Width, target.Height, source.ColorType, source.AlphaType);
        var sampling = new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear);

        return source.Resize(info, sampling)
            ?? throw new InvalidOperationException("Scaling the image failed.");
    }

    /// <summary>Turns stored pixels upright for the EXIF origin. The caller disposes the result.</summary>
    internal static SKBitmap ApplyOrientation(SKBitmap source, SKEncodedOrigin origin)
    {
        var transform = OrientationTransform.For(origin, source.Width, source.Height);
        var upright = new SKBitmap(new SKImageInfo(transform.Width, transform.Height, source.ColorType, source.AlphaType));

        // Orientation only moves whole pixels, so no filtering is needed.
        using var image = SKImage.FromBitmap(source);
        using var canvas = new SKCanvas(upright);
        canvas.SetMatrix(transform.Matrix);
        canvas.DrawImage(image, 0, 0, new SKSamplingOptions(SKFilterMode.Nearest), paint: null);

        return upright;
    }
}
