using Bindery.Core.Imaging;
using Bindery.Core.Models;

namespace Bindery.Core.Storage;

/// <summary>
/// Stores the pictures found on text pages (#92) and keeps them up to date with the rules that find them
/// (<see cref="IPictureRegionFinder.Version"/>): pages recognized before the rules changed are searched again.
/// </summary>
public interface IPagePictureRepository
{
    /// <summary>The pictures of the book's pages, dismissed ones included, each page's from top to bottom.</summary>
    Task<IReadOnlyList<PagePicture>> GetForBookAsync(Guid bookId, CancellationToken cancellationToken = default);

    /// <summary>The pictures of one page, dismissed ones included, from top to bottom.</summary>
    Task<IReadOnlyList<PagePicture>> GetForPageAsync(Guid pageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Completed text and illustration pages with a stored layout that were searched for pictures with rules older than
    /// <paramref name="version"/>, in reading order, at most <paramref name="limit"/>. Illustration pages are searched
    /// too, so a picture across a double page on them is found (#103).
    /// </summary>
    Task<IReadOnlyList<OutdatedPage>> GetOutdatedAsync(int version, int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces the page's suggested pictures with <paramref name="regions"/> and records <paramref name="version"/>,
    /// in one transaction. Pictures the user marked stay, and so does every dismissed one: a region found where the
    /// user dismissed a picture is not added again. Does nothing if the page is gone, no longer completed or already
    /// searched with <paramref name="version"/> or newer.
    /// </summary>
    /// <returns>Whether the page was updated.</returns>
    Task<bool> ReplaceAsync(
        Guid pageId,
        IReadOnlyList<PictureRegion> regions,
        int version,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Records <paramref name="version"/> for a page that could not be searched, leaving its pictures as they are,
    /// so it is not tried again until the rules change.
    /// </summary>
    Task MarkAsync(Guid pageId, int version, CancellationToken cancellationToken = default);
}
