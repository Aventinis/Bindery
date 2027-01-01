namespace Bindery.Core.Imaging;

/// <summary>
/// Measures how sharp the text of a photo is, separately for vertical strips of it (the two pages of a double
/// page). Implementations decode the image downscaled, so the full-resolution image is never held in memory.
/// </summary>
public interface ISharpnessMeter
{
    /// <summary>
    /// Measures each of <paramref name="parts"/> of the image at <paramref name="imagePath"/> after applying its
    /// EXIF orientation. Returns one result per part, in the same order.
    /// </summary>
    /// <exception cref="FileNotFoundException">The file does not exist.</exception>
    /// <exception cref="InvalidDataException">The file is not a readable image.</exception>
    Task<IReadOnlyList<PartSharpness>> MeasureAsync(
        string imagePath,
        IReadOnlyList<HorizontalRange> parts,
        CancellationToken cancellationToken = default);
}
