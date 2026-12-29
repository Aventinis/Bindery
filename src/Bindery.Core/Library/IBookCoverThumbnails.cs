namespace Bindery.Core.Library;

/// <summary>
/// Small preview images of book covers for the library, cut from the photo previews and kept in a cache.
/// </summary>
public interface IBookCoverThumbnails
{
    /// <summary>
    /// Returns the path of the preview of the book's cover – the chosen cover page, else the first page, else the
    /// first photo – creating it if needed, or <see langword="null"/> if the book has no photo with a preview. The
    /// path changes whenever the cover would look different.
    /// </summary>
    Task<string?> GetAsync(Guid bookId, CancellationToken cancellationToken = default);

    /// <summary>Removes the cached previews of a book.</summary>
    void Remove(Guid bookId);
}
