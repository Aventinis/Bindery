using Bindery.Core.Text;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>Returns the same text for every book.</summary>
internal sealed class FixedBookTextService(BookText text) : IBookTextService
{
    public Task<BookText> ComposeAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(text);
    }
}
