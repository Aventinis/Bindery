using Bindery.Core.Imaging;
using Bindery.Imaging.Decoding;
using SkiaSharp;

namespace Bindery.Imaging.Thumbnails;

/// <inheritdoc cref="IThumbnailRenderer"/>
internal sealed class SkiaThumbnailRenderer : IThumbnailRenderer
{
    private const int JpegQuality = 80;

    /// <summary>A narrow strip is decoded at most this much larger than requested before it is cut out.</summary>
    private const int MaxPartScale = 4;

    public Task<PixelSize> RenderAsync(string sourcePath, Stream destination, int maxEdge, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxEdge);

        // Decoding is CPU-bound; keep it off the caller's (possibly UI) thread.
        return Task.Run(() => Render(sourcePath, destination, maxEdge, cancellationToken), cancellationToken);
    }

    public Task<PixelSize> RenderPartAsync(
        string sourcePath,
        HorizontalRange range,
        Stream destination,
        int maxEdge,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
        ArgumentNullException.ThrowIfNull(range);
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxEdge);

        return Task.Run(() => RenderPart(sourcePath, range, destination, maxEdge, cancellationToken), cancellationToken);
    }

    private static PixelSize Render(string sourcePath, Stream destination, int maxEdge, CancellationToken cancellationToken)
    {
        using var upright = ImageDecoder.DecodeUpright(sourcePath, maxEdge, cancellationToken);

        return Encode(upright, destination);
    }

    private static PixelSize RenderPart(
        string sourcePath,
        HorizontalRange range,
        Stream destination,
        int maxEdge,
        CancellationToken cancellationToken)
    {
        // The strip is narrower than the image: decode larger, so a tall strip still gets its full height.
        var decodeEdge = (int)Math.Ceiling(maxEdge / Math.Max(range.Width, 1.0 / MaxPartScale));
        using var upright = ImageDecoder.DecodeUpright(sourcePath, decodeEdge, cancellationToken);
        using var part = Cut(upright, range);
        cancellationToken.ThrowIfCancellationRequested();

        var target = ImageDecoder.GetTargetSize(part.Info.Size, maxEdge);

        if (target == part.Info.Size)
        {
            return Encode(part, destination);
        }

        using var resized = ImageDecoder.Resize(part, target);

        return Encode(resized, destination);
    }

    /// <summary>The strip as a bitmap sharing the image's pixels; dispose it before the image.</summary>
    private static SKBitmap Cut(SKBitmap image, HorizontalRange range)
    {
        var left = (int)Math.Round(range.Left * image.Width);
        var right = Math.Max(left + 1, (int)Math.Round(range.Right * image.Width));
        var area = new SKRectI(left, 0, Math.Min(right, image.Width), image.Height);
        var part = new SKBitmap();

        if (!image.ExtractSubset(part, area))
        {
            part.Dispose();
            throw new InvalidOperationException("Cutting the thumbnail failed.");
        }

        return part;
    }

    private static PixelSize Encode(SKBitmap image, Stream destination)
    {
        if (!image.Encode(destination, SKEncodedImageFormat.Jpeg, JpegQuality))
        {
            throw new InvalidOperationException("Encoding the thumbnail failed.");
        }

        return new PixelSize(image.Width, image.Height);
    }
}
