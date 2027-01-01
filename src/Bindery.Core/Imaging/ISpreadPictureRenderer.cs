namespace Bindery.Core.Imaging;

/// <summary>
/// Cuts a picture that runs across both pages of a double page (#102) from the photo as one image: each half
/// straightened with its own page, joined at the fold, including the strip along the fold that the pages leave out.
/// Implementations never hold more than one full-resolution image in memory.
/// </summary>
public interface ISpreadPictureRenderer
{
    /// <summary>Writes the picture as JPEG to <paramref name="destination"/> and returns its size.</summary>
    /// <exception cref="FileNotFoundException">The photo does not exist.</exception>
    /// <exception cref="InvalidDataException">The photo is not a readable image, or the halves do not meet at the fold.</exception>
    /// <exception cref="ArgumentException">The split line does not lie inside the photo.</exception>
    Task<PixelSize> RenderAsync(SpreadPictureRequest request, Stream destination, CancellationToken cancellationToken = default);
}
