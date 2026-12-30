using Bindery.Core.Storage;
using Bindery.Core.Text;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>Hands out <see cref="Outdated"/> pages and records updates and marks, removing them from the list.</summary>
internal sealed class InMemoryPageDerivationRepository : IPageDerivationRepository
{
    public List<OutdatedPage> Outdated { get; } = [];

    public Dictionary<Guid, (DerivedPage Derived, int Version)> Updates { get; } = [];

    public Dictionary<Guid, int> Marks { get; } = [];

    public List<int> RequestedVersions { get; } = [];

    public Task<IReadOnlyList<OutdatedPage>> GetOutdatedAsync(int version, int limit, CancellationToken cancellationToken = default)
    {
        RequestedVersions.Add(version);
        IReadOnlyList<OutdatedPage> batch = [.. Outdated.Take(limit)];

        return Task.FromResult(batch);
    }

    public Task<bool> UpdateAsync(Guid pageId, DerivedPage derived, int version, CancellationToken cancellationToken = default)
    {
        Updates[pageId] = (derived, version);

        return Task.FromResult(Outdated.RemoveAll(page => page.PageId == pageId) > 0);
    }

    public Task MarkAsync(Guid pageId, int version, CancellationToken cancellationToken = default)
    {
        Marks[pageId] = version;
        Outdated.RemoveAll(page => page.PageId == pageId);

        return Task.CompletedTask;
    }
}
