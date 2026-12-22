namespace Bindery.Core.Imaging;

/// <summary>
/// Finds the gutter of a photo that shows an open double page. The photo is expected upright with the
/// gutter running from top to bottom (taken in landscape). Implementations decode the image downscaled,
/// so the full-resolution image is never held in memory.
/// </summary>
public interface IGutterDetector
{
    /// <summary>
    /// Detects the gutter in the image at <paramref name="imagePath"/> after applying its EXIF orientation.
    /// Without a clear gutter it returns the image centre with a low confidence.
    /// </summary>
    /// <exception cref="FileNotFoundException">The file does not exist.</exception>
    /// <exception cref="InvalidDataException">The file is not a readable image.</exception>
    Task<GutterDetection> DetectAsync(string imagePath, CancellationToken cancellationToken = default);
}
