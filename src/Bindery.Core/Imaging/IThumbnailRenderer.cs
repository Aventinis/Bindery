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

    /// <summary>
    /// Like <see cref="RenderAsync"/>, but writes only the strip <paramref name="range"/> of the upright image (e.g.
    /// one page of a double page), scaled so its longer edge is at most <paramref name="maxEdge"/> pixels.
    /// </summary>
    /// <exception cref="InvalidDataException">The file is not a readable image.</exception>
    Task<PixelSize> RenderPartAsync(
        string sourcePath,
        HorizontalRange range,
        Stream destination,
        int maxEdge,
        CancellationToken cancellationToken = default);
}
