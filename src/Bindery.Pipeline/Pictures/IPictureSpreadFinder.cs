namespace Bindery.Pipeline.Pictures;

/// <summary>
/// Finds the pictures that run across both pages of a double page (#102) among the pictures found on each page.
/// </summary>
internal interface IPictureSpreadFinder
{
    /// <summary>The book's pictures across a double page, in no particular order; each picture is in at most one.</summary>
    Task<IReadOnlyList<PictureSpread>> FindAsync(Guid bookId, CancellationToken cancellationToken = default);
}
