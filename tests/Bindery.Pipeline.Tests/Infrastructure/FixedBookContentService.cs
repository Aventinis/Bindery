using Bindery.Core.Text;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>Returns the same content for every book.</summary>
internal sealed class FixedBookContentService(BookContent content) : IBookContentService
{
    public Task<BookContent> ComposeAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(content);
    }
}
