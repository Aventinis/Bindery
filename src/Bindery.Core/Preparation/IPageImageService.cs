using Bindery.Core.Imaging;

namespace Bindery.Core.Preparation;

/// <summary>
/// Creates the prepared image of a stored page from its capture and split line. Prepared images are not
/// stored: they are created right before they are needed (e.g. for text recognition) and thrown away
/// afterwards.
/// </summary>
public interface IPageImageService
{
    /// <summary>
    /// Prepares the page and writes it as JPEG to <paramref name="destination"/>. A double page without a
    /// split line is split first.
    /// </summary>
    /// <param name="pageId">The page to prepare.</param>
    /// <param name="destination">Receives the JPEG.</param>
    /// <param name="options">The steps to apply; <see cref="PagePreparationOptions.ForRecognition"/> if omitted.</param>
    /// <param name="cancellationToken">Cancels the preparation.</param>
    /// <exception cref="Storage.EntityNotFoundException">The page or its capture does not exist.</exception>
    /// <exception cref="FileNotFoundException">The capture's image is missing.</exception>
    Task<PreparedPage> PrepareAsync(
        Guid pageId,
        Stream destination,
        PagePreparationOptions? options = null,
        CancellationToken cancellationToken = default);
}
