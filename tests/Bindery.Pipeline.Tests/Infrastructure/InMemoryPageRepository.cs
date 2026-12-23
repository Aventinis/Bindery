using Bindery.Core.Models;
using Bindery.Core.Storage;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>
/// Keeps pages in a list with the semantics of <see cref="IPageRepository.SetPagesForCaptureAsync"/>:
/// kept sides keep their ids and are reset to pending.
/// </summary>
internal sealed class InMemoryPageRepository : IPageRepository
{
    private readonly List<Page> _pages = [];

    public int SetPagesCalls { get; private set; }

    public Task<IReadOnlyList<Page>> SetPagesForCaptureAsync(
        Guid captureId,
        IReadOnlyCollection<PageSide> sides,
        CancellationToken cancellationToken = default)
    {
        SetPagesCalls++;
        _pages.RemoveAll(page => page.CaptureId == captureId && !sides.Contains(page.Side));

        foreach (var side in sides)
        {
            var existing = _pages.FindIndex(page => page.CaptureId == captureId && page.Side == side);
            var page = existing >= 0
                ? _pages[existing] with { ProcessingState = PageProcessingState.Pending, ProcessingError = null }
                : new Page(Guid.CreateVersion7(), Guid.Empty, captureId, side, PageProcessingState.Pending, null);

            if (existing >= 0)
            {
                _pages[existing] = page;
            }
            else
            {
                _pages.Add(page);
            }
        }

        return GetByCaptureAsync(captureId, cancellationToken);
    }

    public Task<IReadOnlyList<Page>> GetByCaptureAsync(Guid captureId, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Page> result = [.. _pages.Where(page => page.CaptureId == captureId).OrderBy(page => page.Side)];

        return Task.FromResult(result);
    }

    public Task UpdateProcessingStateAsync(
        Guid pageId,
        PageProcessingState state,
        string? error = null,
        CancellationToken cancellationToken = default)
    {
        var index = _pages.FindIndex(page => page.Id == pageId);
        _pages[index] = _pages[index] with { ProcessingState = state, ProcessingError = error };

        return Task.CompletedTask;
    }

    public Task<Page?> GetAsync(Guid pageId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_pages.Find(page => page.Id == pageId));
    }

    public Task<IReadOnlyList<Page>> GetByBookAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }
}
