using Bindery.Core.Imaging;
using Bindery.Core.Models;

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

    /// <summary>
    /// Cuts a picture across a double page (#102) – its halves on the left and the right page of one capture – from the
    /// capture's photo as one image and writes it as JPEG to <paramref name="destination"/>.
    /// </summary>
    /// <param name="left">The half on the left page.</param>
    /// <param name="right">The half on the right page of the same capture.</param>
    /// <param name="destination">Receives the JPEG.</param>
    /// <param name="options">How the pages are prepared; <see cref="PagePreparationOptions.ForRecognition"/> if omitted.</param>
    /// <param name="cancellationToken">Cancels the preparation.</param>
    /// <returns>The size of the written picture.</returns>
    /// <exception cref="Storage.EntityNotFoundException">A page or the capture does not exist.</exception>
    /// <exception cref="ArgumentException">The halves are not on the left and the right page of one capture.</exception>
    /// <exception cref="FileNotFoundException">The capture's image is missing.</exception>
    /// <exception cref="InvalidDataException">The halves do not meet at the fold.</exception>
    Task<PixelSize> PrepareSpreadAsync(
        PagePicture left,
        PagePicture right,
        Stream destination,
        PagePreparationOptions? options = null,
        CancellationToken cancellationToken = default);
}
