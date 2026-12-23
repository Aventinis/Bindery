namespace Bindery.Core.Imaging;

/// <summary>
/// Creates small preview images. Implementations decode the source downscaled, so the full-resolution
/// image is never held in memory.
/// </summary>
public interface IThumbnailRenderer
{
    /// <summary>
    /// Reads the image at <paramref name="sourcePath"/>, applies its EXIF orientation, scales it so its
    /// longer edge is at most <paramref name="maxEdge"/> pixels (never enlarging it) and writes it as JPEG
    /// to <paramref name="destination"/>. Returns the size of the written image.
    /// </summary>
    /// <exception cref="InvalidDataException">The file is not a readable image.</exception>
    Task<PixelSize> RenderAsync(string sourcePath, Stream destination, int maxEdge, CancellationToken cancellationToken = default);
}
