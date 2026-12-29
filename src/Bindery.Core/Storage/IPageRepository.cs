using Bindery.Core.Models;

namespace Bindery.Core.Storage;

/// <summary>
/// Stores the logical pages cut from captures.
/// </summary>
public interface IPageRepository
{
    /// <summary>
    /// Defines which pages a capture consists of: either only <see cref="PageSide.Single"/>, or
    /// <see cref="PageSide.Left"/> and/or <see cref="PageSide.Right"/>. Existing pages whose side is kept
    /// keep their id (so chapters, texts and roles stay attached) and are reset to
    /// <see cref="PageProcessingState.Pending"/>; pages of removed sides are deleted with their files.
    /// Returns the pages of the capture in reading order.
    /// </summary>
    /// <exception cref="EntityNotFoundException">The capture does not exist.</exception>
    /// <exception cref="ArgumentException">The combination of sides is invalid.</exception>
    Task<IReadOnlyList<Page>> SetPagesForCaptureAsync(
        Guid captureId,
        IReadOnlyCollection<PageSide> sides,
        CancellationToken cancellationToken = default);

    /// <summary>Returns the page or <see langword="null"/> if it does not exist.</summary>
    Task<Page?> GetAsync(Guid pageId, CancellationToken cancellationToken = default);

    /// <summary>Returns the pages of a book in reading order (capture position, then side).</summary>
    Task<IReadOnlyList<Page>> GetByBookAsync(Guid bookId, CancellationToken cancellationToken = default);

    /// <summary>Returns the pages of a capture in reading order; empty if it has none (yet).</summary>
    Task<IReadOnlyList<Page>> GetByCaptureAsync(Guid captureId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sets the role the user chose for a page; later recognition runs keep it. The page's text and processing
    /// state stay as they are.
    /// </summary>
    /// <exception cref="EntityNotFoundException">The page does not exist.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="role"/> is not a defined role.</exception>
    Task SetRoleAsync(Guid pageId, PageRole role, CancellationToken cancellationToken = default);

    /// <summary>Records the processing progress of a page.</summary>
    /// <exception cref="EntityNotFoundException">The page does not exist.</exception>
    Task UpdateProcessingStateAsync(
        Guid pageId,
        PageProcessingState state,
        string? error = null,
        CancellationToken cancellationToken = default);
}
