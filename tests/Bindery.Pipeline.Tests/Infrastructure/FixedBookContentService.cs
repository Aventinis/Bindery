using Bindery.Core.Text;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>Returns the same content for every book.</summary>
internal sealed class FixedBookContentService(BookContent content) : IBookContentService
{
    /// <summary>Runs while composing, e.g. to change the book meanwhile.</summary>
    public Action? Composing { get; set; }

    public Task<BookContent> ComposeAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        Composing?.Invoke();

        return Task.FromResult(content);
    }
}
