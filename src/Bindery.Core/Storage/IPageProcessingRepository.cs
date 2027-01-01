using Bindery.Core.Models;
using Bindery.Core.Processing;

namespace Bindery.Core.Storage;

/// <summary>
/// The persistent processing queue: the processing state of pages, changed only through these transitions so
/// that an interrupted or outdated run can never mark a page as done.
/// </summary>
public interface IPageProcessingRepository
{
    /// <summary>Returns pages left in processing by a killed app to pending; returns how many.</summary>
    Task<int> ResetInterruptedAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Takes the next pending page – of <paramref name="preferredBookId"/> first, then of the oldest book, each in
    /// reading order – and marks it as processing, atomically. Returns <see langword="null"/> if none is pending.
    /// </summary>
    Task<Page?> ClaimNextAsync(Guid? preferredBookId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stores the recognized text, layout, suggested role and found pictures and marks the page completed, in one
    /// transaction – only if the page is still processing (it may have been reset or deleted meanwhile). Text the
    /// user edited, a role the user chose and pictures the user marked or dismissed are kept; the layout is always
    /// replaced.
    /// </summary>
    /// <returns>Whether the page was completed.</returns>
    Task<bool> CompleteAsync(
        Guid pageId,
        PageRecognition recognition,
        CancellationToken cancellationToken = default);

    /// <summary>Marks the page failed with <paramref name="error"/>, only if it is still processing.</summary>
    /// <returns>Whether the page was marked.</returns>
    Task<bool> FailAsync(Guid pageId, string error, CancellationToken cancellationToken = default);

    /// <summary>Returns the book's failed pages to pending; returns how many.</summary>
    Task<int> RetryFailedAsync(Guid bookId, CancellationToken cancellationToken = default);

    /// <summary>Counts the book's pages by processing state.</summary>
    Task<BookProcessingProgress> GetProgressAsync(Guid bookId, CancellationToken cancellationToken = default);

    /// <summary>Captures of all books that have no pages yet, oldest book first, in reading order.</summary>
    Task<IReadOnlyList<ScanCapture>> GetCapturesWithoutPagesAsync(CancellationToken cancellationToken = default);
}
