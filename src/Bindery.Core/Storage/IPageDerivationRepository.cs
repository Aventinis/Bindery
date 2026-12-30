using Bindery.Core.Text;

namespace Bindery.Core.Storage;

/// <summary>
/// Keeps the derived text and suggested role of recognized pages up to date with the derivation rules
/// (<see cref="IPageDerivation.Version"/>), without running OCR again. Text the user edited and roles the user
/// chose are never replaced.
/// </summary>
public interface IPageDerivationRepository
{
    /// <summary>
    /// Completed pages with a stored layout whose derivation is older than <paramref name="version"/>, in reading
    /// order, at most <paramref name="limit"/>.
    /// </summary>
    Task<IReadOnlyList<OutdatedPage>> GetOutdatedAsync(int version, int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stores a new derivation of a page in one transaction: the text unless the user edited it, the role unless
    /// the user chose it, and the version. Does nothing if the page is gone, no longer completed or already
    /// derived with <paramref name="version"/> or newer.
    /// </summary>
    /// <returns>Whether the page was updated.</returns>
    Task<bool> UpdateAsync(Guid pageId, DerivedPage derived, int version, CancellationToken cancellationToken = default);

    /// <summary>
    /// Records <paramref name="version"/> for a page whose layout could not be derived, leaving its text and role
    /// as they are, so it is not tried again until the rules change.
    /// </summary>
    Task MarkAsync(Guid pageId, int version, CancellationToken cancellationToken = default);
}
