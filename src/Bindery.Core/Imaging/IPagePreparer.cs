namespace Bindery.Core.Imaging;

/// <summary>
/// Turns a page of a photo into an image for text recognition: cut out along the split line, background
/// cropped, slant corrected, scaled down and converted to grey. Implementations never hold more than one
/// full-resolution image in memory.
/// </summary>
public interface IPagePreparer
{
    /// <summary>Prepares the requested page and writes it as JPEG to <paramref name="destination"/>.</summary>
    /// <exception cref="FileNotFoundException">The photo does not exist.</exception>
    /// <exception cref="InvalidDataException">The photo is not a readable image.</exception>
    /// <exception cref="ArgumentException">A half page is requested without a valid split line.</exception>
    Task<PreparedPage> PrepareAsync(PagePreparationRequest request, Stream destination, CancellationToken cancellationToken = default);
}
