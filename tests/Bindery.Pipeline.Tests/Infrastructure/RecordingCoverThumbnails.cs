using Bindery.Core.Library;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>Has no previews and records which books' previews were removed.</summary>
internal sealed class RecordingCoverThumbnails : IBookCoverThumbnails
{
    public List<Guid> Removed { get; } = [];

    public Task<string?> GetAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<string?>(null);
    }

    public void Remove(Guid bookId)
    {
        Removed.Add(bookId);
    }
}
