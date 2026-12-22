using Bindery.Core.Imaging;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>
/// Writes a fixed byte sequence as "thumbnail" and records which images it was asked to render.
/// </summary>
internal sealed class FakeThumbnailRenderer : IThumbnailRenderer
{
    public static readonly byte[] Content = [1, 2, 3];

    public static readonly PixelSize Size = new(4, 3);

    public List<string> RenderedSources { get; } = [];

    /// <summary>If set, rendering throws it.</summary>
    public Exception? Failure { get; set; }

    public async Task<PixelSize> RenderAsync(string sourcePath, Stream destination, int maxEdge, CancellationToken cancellationToken = default)
    {
        RenderedSources.Add(sourcePath);

        if (Failure is not null)
        {
            throw Failure;
        }

        await destination.WriteAsync(Content, cancellationToken);

        return Size;
    }
}
