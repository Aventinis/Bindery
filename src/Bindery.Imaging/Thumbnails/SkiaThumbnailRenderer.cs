using Bindery.Core.Imaging;
using SkiaSharp;

namespace Bindery.Imaging.Thumbnails;

/// <inheritdoc cref="IThumbnailRenderer"/>
internal sealed class SkiaThumbnailRenderer : IThumbnailRenderer
{
    private const int JpegQuality = 80;

    public Task RenderAsync(string sourcePath, Stream destination, int maxEdge, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxEdge);

        // Decoding is CPU-bound; keep it off the caller's (possibly UI) thread.
        return Task.Run(() => Render(sourcePath, destination, maxEdge, cancellationToken), cancellationToken);
    }

    private static void Render(string sourcePath, Stream destination, int maxEdge, CancellationToken cancellationToken)
    {
        using var codec = OpenCodec(sourcePath);
        var target = GetTargetSize(codec.Info.Size, maxEdge);

        using var decoded = DecodeDownscaled(codec, target);
        cancellationToken.ThrowIfCancellationRequested();

        using var resized = Resize(decoded, target);
        using var upright = ApplyOrientation(resized, codec.EncodedOrigin);
        cancellationToken.ThrowIfCancellationRequested();

        if (!upright.Encode(destination, SKEncodedImageFormat.Jpeg, JpegQuality))
        {
            throw new InvalidOperationException("Encoding the thumbnail failed.");
        }
    }

    private static SKCodec OpenCodec(string sourcePath)
    {
        if (!File.Exists(sourcePath))
        {
            throw new FileNotFoundException("The image does not exist.", sourcePath);
        }

        return SKCodec.Create(sourcePath)
            ?? throw new InvalidDataException($"'{sourcePath}' is not a readable image.");
    }

    /// <summary>Size of the thumbnail before orientation, keeping the aspect ratio; never enlarged.</summary>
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

    private static SKBitmap DecodeDownscaled(SKCodec codec, SKSizeI target)
    {
        // JPEG can be decoded at 1/2, 1/4 or 1/8 directly, so the full-size bitmap is never allocated.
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

    private static SKBitmap Resize(SKBitmap source, SKSizeI target)
    {
        var info = new SKImageInfo(target.Width, target.Height, source.ColorType, source.AlphaType);
        var sampling = new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear);

        return source.Resize(info, sampling)
            ?? throw new InvalidOperationException("Scaling the thumbnail failed.");
    }

    private static SKBitmap ApplyOrientation(SKBitmap source, SKEncodedOrigin origin)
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
