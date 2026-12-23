using Bindery.Core.Imaging;
using Bindery.Imaging.Decoding;
using SkiaSharp;

namespace Bindery.Imaging.Thumbnails;

/// <inheritdoc cref="IThumbnailRenderer"/>
internal sealed class SkiaThumbnailRenderer : IThumbnailRenderer
{
    private const int JpegQuality = 80;

    public Task<PixelSize> RenderAsync(string sourcePath, Stream destination, int maxEdge, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxEdge);

        // Decoding is CPU-bound; keep it off the caller's (possibly UI) thread.
        return Task.Run(() => Render(sourcePath, destination, maxEdge, cancellationToken), cancellationToken);
    }

    private static PixelSize Render(string sourcePath, Stream destination, int maxEdge, CancellationToken cancellationToken)
    {
        using var upright = ImageDecoder.DecodeUpright(sourcePath, maxEdge, cancellationToken);

        if (!upright.Encode(destination, SKEncodedImageFormat.Jpeg, JpegQuality))
        {
            throw new InvalidOperationException("Encoding the thumbnail failed.");
        }

        return new PixelSize(upright.Width, upright.Height);
    }
}
