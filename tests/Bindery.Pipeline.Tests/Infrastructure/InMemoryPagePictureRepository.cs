using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Core.Storage;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>
/// Holds <see cref="Pictures"/> and hands out <see cref="Outdated"/> pages, recording replacements and marks and
/// removing those pages from the list.
/// </summary>
internal sealed class InMemoryPagePictureRepository : IPagePictureRepository
{
    public List<PagePicture> Pictures { get; } = [];

    public List<OutdatedPage> Outdated { get; } = [];

    public Dictionary<Guid, (IReadOnlyList<PictureRegion> Regions, int Version)> Replacements { get; } = [];

    public Dictionary<Guid, int> Marks { get; } = [];

    public Task<IReadOnlyList<PagePicture>> GetForBookAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<PagePicture> pictures = [.. Pictures];

        return Task.FromResult(pictures);
    }

    public Task<IReadOnlyList<PagePicture>> GetForPageAsync(Guid pageId, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<PagePicture> pictures = [.. Pictures.Where(picture => picture.PageId == pageId)];

        return Task.FromResult(pictures);
    }

    public Task<IReadOnlyList<OutdatedPage>> GetOutdatedAsync(int version, int limit, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<OutdatedPage> batch = [.. Outdated.Take(limit)];

        return Task.FromResult(batch);
    }

    public Task<bool> ReplaceAsync(
        Guid pageId,
        IReadOnlyList<PictureRegion> regions,
        int version,
        CancellationToken cancellationToken = default)
    {
        Replacements[pageId] = (regions, version);

        return Task.FromResult(Outdated.RemoveAll(page => page.PageId == pageId) > 0);
    }

    public Task MarkAsync(Guid pageId, int version, CancellationToken cancellationToken = default)
    {
        Marks[pageId] = version;
        Outdated.RemoveAll(page => page.PageId == pageId);

        return Task.CompletedTask;
    }
}
