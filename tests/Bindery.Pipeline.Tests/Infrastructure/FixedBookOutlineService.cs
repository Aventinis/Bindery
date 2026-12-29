using Bindery.Core.Text;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>Returns the same outline for every book.</summary>
internal sealed class FixedBookOutlineService(BookOutline outline) : IBookOutlineService
{
    public Task<BookOutline> LoadAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(outline);
    }
}
