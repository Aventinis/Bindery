using Bindery.Core.Models;
using Bindery.Core.Storage;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>
/// Keeps the versions of the books added to it; <see cref="Change"/> stands in for the triggers of the database.
/// </summary>
internal sealed class InMemoryBookVersionRepository : IBookVersionRepository
{
    private readonly Dictionary<Guid, BookVersions> _versions = [];

    public void Add(Guid bookId, long contentVersion = 0, long? exportedVersion = null, string? exportedRules = null)
    {
        _versions[bookId] = new BookVersions(contentVersion, exportedVersion, exportedRules);
    }

    /// <summary>Raises the content version, as a change to the book's content does.</summary>
    public void Change(Guid bookId)
    {
        var current = _versions[bookId];
        _versions[bookId] = current with { ContentVersion = current.ContentVersion + 1 };
    }

    public Task<BookVersions?> GetAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_versions.GetValueOrDefault(bookId));
    }

    public Task MarkExportedAsync(Guid bookId, long contentVersion, string rules, CancellationToken cancellationToken = default)
    {
        if (!_versions.TryGetValue(bookId, out var current))
        {
            throw new EntityNotFoundException(nameof(Book), bookId);
        }

        _versions[bookId] = current with { ExportedVersion = contentVersion, ExportedRules = rules };

        return Task.CompletedTask;
    }
}
