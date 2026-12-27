using Bindery.Core.Models;
using Bindery.Core.Storage;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>
/// Keeps pages in a list with the semantics of <see cref="IPageRepository.SetPagesForCaptureAsync"/>:
/// kept sides keep their ids and are reset to pending. Thread-safe, so a background worker and the test can
/// use it at the same time. With a capture repository, pages get the book id of their capture.
/// </summary>
internal sealed class InMemoryPageRepository(InMemoryCaptureRepository? captures = null) : IPageRepository
{
    private readonly List<Page> _pages = [];
    private readonly Lock _lock = new();
    private int _setPagesCalls;

    public int SetPagesCalls => Volatile.Read(ref _setPagesCalls);

    /// <summary>A copy of all pages.</summary>
    public IReadOnlyList<Page> Snapshot()
    {
        lock (_lock)
        {
            return [.. _pages];
        }
    }

    /// <summary>Replaces a page under the lock if <paramref name="change"/> returns a new version of it.</summary>
    /// <returns>Whether the page existed and was changed.</returns>
    public bool TryChange(Guid pageId, Func<Page, Page?> change)
    {
        lock (_lock)
        {
            var index = _pages.FindIndex(page => page.Id == pageId);

            if (index < 0 || change(_pages[index]) is not { } changed)
            {
                return false;
            }

            _pages[index] = changed;

            return true;
        }
    }

    public Task<IReadOnlyList<Page>> SetPagesForCaptureAsync(
        Guid captureId,
        IReadOnlyCollection<PageSide> sides,
        CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _setPagesCalls);

        lock (_lock)
        {
            _pages.RemoveAll(page => page.CaptureId == captureId && !sides.Contains(page.Side));

            foreach (var side in sides)
            {
                SetPage(captureId, side);
            }
        }

        return GetByCaptureAsync(captureId, cancellationToken);
    }

    public Task<IReadOnlyList<Page>> GetByCaptureAsync(Guid captureId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            IReadOnlyList<Page> result = [.. _pages.Where(page => page.CaptureId == captureId).OrderBy(page => page.Side)];

            return Task.FromResult(result);
        }
    }

    public Task UpdateProcessingStateAsync(
        Guid pageId,
        PageProcessingState state,
        string? error = null,
        CancellationToken cancellationToken = default)
    {
        TryChange(pageId, page => page with { ProcessingState = state, ProcessingError = error });

        return Task.CompletedTask;
    }

    public Task SetRoleAsync(Guid pageId, PageRole role, CancellationToken cancellationToken = default)
    {
        if (!TryChange(pageId, page => page with { Role = role, RoleSource = PageRoleSource.User }))
        {
            throw new EntityNotFoundException(nameof(Page), pageId);
        }

        return Task.CompletedTask;
    }

    public Task<Page?> GetAsync(Guid pageId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            return Task.FromResult(_pages.Find(page => page.Id == pageId));
        }
    }

    /// <summary>The pages of a book in reading order; needs the capture repository for the positions.</summary>
    public Task<IReadOnlyList<Page>> GetByBookAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        var positions = (captures?.Captures ?? []).ToDictionary(capture => capture.Id, capture => capture.Position);

        lock (_lock)
        {
            IReadOnlyList<Page> result =
            [
                .. _pages
                    .Where(page => page.BookId == bookId)
                    .OrderBy(page => positions.GetValueOrDefault(page.CaptureId))
                    .ThenBy(page => page.Side),
            ];

            return Task.FromResult(result);
        }
    }

    /// <summary>Removes the pages of a capture, like deleting the capture does.</summary>
    public void RemoveCapture(Guid captureId)
    {
        lock (_lock)
        {
            _pages.RemoveAll(page => page.CaptureId == captureId);
        }
    }

    private void SetPage(Guid captureId, PageSide side)
    {
        var existing = _pages.FindIndex(page => page.CaptureId == captureId && page.Side == side);

        if (existing >= 0)
        {
            _pages[existing] = _pages[existing] with { ProcessingState = PageProcessingState.Pending, ProcessingError = null };
            return;
        }

        var bookId = captures?.Captures.FirstOrDefault(capture => capture.Id == captureId)?.BookId ?? Guid.Empty;
        _pages.Add(new Page(Guid.CreateVersion7(), bookId, captureId, side, PageProcessingState.Pending, null));
    }
}
