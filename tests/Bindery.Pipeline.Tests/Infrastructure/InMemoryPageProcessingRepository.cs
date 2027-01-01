using System.Collections.Concurrent;
using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Core.Ocr;
using Bindery.Core.Processing;
using Bindery.Core.Storage;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>
/// The processing queue on top of the in-memory pages, with the same transitions as the SQLite repository.
/// </summary>
internal sealed class InMemoryPageProcessingRepository(
    InMemoryPageRepository pages,
    InMemoryCaptureRepository captures) : IPageProcessingRepository
{
    private readonly Lock _claimLock = new();

    /// <summary>Stored texts and confidences by page id.</summary>
    public ConcurrentDictionary<Guid, (string Text, double? Confidence)> Texts { get; } = new();

    /// <summary>Stored layouts by page id.</summary>
    public ConcurrentDictionary<Guid, OcrResult> Layouts { get; } = new();

    /// <summary>Stored derivation versions by page id.</summary>
    public ConcurrentDictionary<Guid, int> DerivationVersions { get; } = new();

    /// <summary>Stored pictures and the version that found them, by page id, for pages that were searched.</summary>
    public ConcurrentDictionary<Guid, (IReadOnlyList<PictureRegion> Regions, int Version)> Pictures { get; } = new();

    /// <summary>Order in which pages were claimed.</summary>
    public ConcurrentQueue<Guid> Claimed { get; } = new();

    private Exception? _claimFailure;

    /// <summary>If set, the next claim throws it once.</summary>
    public Exception? ClaimFailure
    {
        get => Volatile.Read(ref _claimFailure);
        set => Volatile.Write(ref _claimFailure, value);
    }

    public Task<int> ResetInterruptedAsync(CancellationToken cancellationToken = default)
    {
        var reset = pages.Snapshot()
            .Count(page => pages.TryChange(page.Id, ResetIfProcessing));

        return Task.FromResult(reset);
    }

    public Task<Page?> ClaimNextAsync(Guid? preferredBookId, CancellationToken cancellationToken = default)
    {
        if (Interlocked.Exchange(ref _claimFailure, null) is { } failure)
        {
            return Task.FromException<Page?>(failure);
        }

        lock (_claimLock)
        {
            var positions = captures.Captures.ToDictionary(capture => capture.Id, capture => capture.Position);
            var next = pages.Snapshot()
                .Where(page => page.ProcessingState == PageProcessingState.Pending && positions.ContainsKey(page.CaptureId))
                .OrderByDescending(page => page.BookId == preferredBookId)
                .ThenBy(page => positions[page.CaptureId])
                .ThenBy(page => page.Side)
                .FirstOrDefault();

            if (next is null)
            {
                return Task.FromResult<Page?>(null);
            }

            var claimed = next with { ProcessingState = PageProcessingState.Processing, ProcessingError = null };
            pages.TryChange(next.Id, _ => claimed);
            Claimed.Enqueue(next.Id);

            return Task.FromResult<Page?>(claimed);
        }
    }

    public Task<bool> CompleteAsync(
        Guid pageId,
        PageRecognition recognition,
        CancellationToken cancellationToken = default)
    {
        var completed = pages.TryChange(pageId, page => Complete(page, recognition.SuggestedRole));

        if (completed)
        {
            Texts[pageId] = (recognition.Text, recognition.Confidence);
            Layouts[pageId] = recognition.Layout;
            DerivationVersions[pageId] = recognition.DerivationVersion;

            if (recognition.Pictures is { } pictures)
            {
                Pictures[pageId] = (pictures, recognition.PictureVersion);
            }
        }

        return Task.FromResult(completed);
    }

    public Task<bool> FailAsync(Guid pageId, string error, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(pages.TryChange(pageId, page => FromProcessing(page, PageProcessingState.Failed, error)));
    }

    public Task<int> RetryFailedAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        var retried = pages.Snapshot()
            .Where(page => page.BookId == bookId && page.ProcessingState == PageProcessingState.Failed)
            .Count(page => pages.TryChange(page.Id, failed => failed with { ProcessingState = PageProcessingState.Pending, ProcessingError = null }));

        return Task.FromResult(retried);
    }

    public Task<BookProcessingProgress> GetProgressAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        var ofBook = pages.Snapshot().Where(page => page.BookId == bookId).ToList();
        var progress = new BookProcessingProgress(
            ofBook.Count,
            ofBook.Count(page => page.ProcessingState == PageProcessingState.Completed),
            ofBook.Count(page => page.ProcessingState == PageProcessingState.Failed));

        return Task.FromResult(progress);
    }

    public Task<IReadOnlyList<ScanCapture>> GetCapturesWithoutPagesAsync(CancellationToken cancellationToken = default)
    {
        var withPages = pages.Snapshot().Select(page => page.CaptureId).ToHashSet();
        IReadOnlyList<ScanCapture> result = [.. captures.Captures.Where(capture => !withPages.Contains(capture.Id))];

        return Task.FromResult(result);
    }

    public PageProcessingState? StateOf(Guid pageId)
    {
        return pages.Snapshot().FirstOrDefault(page => page.Id == pageId)?.ProcessingState;
    }

    private static Page? ResetIfProcessing(Page page)
    {
        return page.ProcessingState == PageProcessingState.Processing
            ? page with { ProcessingState = PageProcessingState.Pending }
            : null;
    }

    /// <summary>Completes a processing page; a suggested role is replaced, one the user chose stays.</summary>
    private static Page? Complete(Page page, PageRole suggestedRole)
    {
        var completed = FromProcessing(page, PageProcessingState.Completed, null);

        return completed is not null && completed.RoleSource == PageRoleSource.Suggested
            ? completed with { Role = suggestedRole }
            : completed;
    }

    private static Page? FromProcessing(Page page, PageProcessingState state, string? error)
    {
        return page.ProcessingState == PageProcessingState.Processing
            ? page with { ProcessingState = state, ProcessingError = error }
            : null;
    }
}
