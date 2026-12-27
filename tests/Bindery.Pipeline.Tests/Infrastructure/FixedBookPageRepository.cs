using Bindery.Core.Models;
using Bindery.Core.Storage;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>Returns a fixed list of pages as the pages of every book and finds pages by id; nothing else is supported.</summary>
internal sealed class FixedBookPageRepository(IReadOnlyList<Page> pages) : IPageRepository
{
    public Task<IReadOnlyList<Page>> GetByBookAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(pages);
    }

    public Task<IReadOnlyList<Page>> SetPagesForCaptureAsync(
        Guid captureId,
        IReadOnlyCollection<PageSide> sides,
        CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public Task<Page?> GetAsync(Guid pageId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(pages.FirstOrDefault(page => page.Id == pageId));
    }

    public Task<IReadOnlyList<Page>> GetByCaptureAsync(Guid captureId, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public Task SetRoleAsync(Guid pageId, PageRole role, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public Task UpdateProcessingStateAsync(
        Guid pageId,
        PageProcessingState state,
        string? error = null,
        CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }
}
