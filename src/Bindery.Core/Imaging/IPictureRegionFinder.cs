using Bindery.Core.Ocr;

namespace Bindery.Core.Imaging;

/// <summary>
/// Finds the pictures on a page that also holds text (#92): areas with print but no running text. Strict – in doubt
/// a page has no picture, so small ornaments, blank paper and drawn frames around the text are never one.
/// Implementations decode the image downscaled, so the full-resolution image is never held in memory.
/// </summary>
public interface IPictureRegionFinder
{
    /// <summary>
    /// The version of the rules that find pictures. It rises whenever they change, so pages searched with older
    /// rules are searched again.
    /// </summary>
    int Version { get; }

    /// <summary>
    /// Finds the pictures on the prepared page at <paramref name="imagePath"/>, whose recognized layout is
    /// <paramref name="layout"/>. Returns them from top to bottom; none if the page has no picture.
    /// </summary>
    /// <exception cref="FileNotFoundException">The file does not exist.</exception>
    /// <exception cref="InvalidDataException">The file is not a readable image.</exception>
    Task<IReadOnlyList<PictureRegion>> FindAsync(
        string imagePath,
        OcrResult layout,
        CancellationToken cancellationToken = default);
}
