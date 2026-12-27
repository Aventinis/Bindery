using Bindery.Core.Models;
using Bindery.Core.Storage;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>Keeps page texts in a dictionary.</summary>
internal sealed class InMemoryPageTextRepository : IPageTextRepository
{
    public Dictionary<Guid, PageText> Texts { get; } = [];

    public Task<PageText> SaveAsync(
        Guid pageId,
        string text,
        PageTextSource source,
        double? confidence,
        CancellationToken cancellationToken = default)
    {
        var saved = new PageText(pageId, text, source, confidence, DateTimeOffset.UnixEpoch);
        Texts[pageId] = saved;

        return Task.FromResult(saved);
    }

    public Task<PageText?> GetAsync(Guid pageId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Texts.GetValueOrDefault(pageId));
    }

    /// <summary>Returns the statuses of all stored texts in the order they were first saved; the book is not checked.</summary>
    public Task<IReadOnlyList<PageTextStatus>> GetStatusesByBookAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<PageTextStatus> statuses = Texts.Values
            .Select(text => new PageTextStatus(text.PageId, text.Source, text.Confidence))
            .ToList();

        return Task.FromResult(statuses);
    }
}
