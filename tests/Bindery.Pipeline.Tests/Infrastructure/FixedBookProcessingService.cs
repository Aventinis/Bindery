using Bindery.Core.Processing;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>Reports the progress set per book; books without one have no pages.</summary>
internal sealed class FixedBookProcessingService : IBookProcessingService
{
    private readonly Dictionary<Guid, BookProcessingProgress> _progress = [];

    public event EventHandler<Guid>? ProgressChanged;

    public event EventHandler? WorkingChanged
    {
        add { }
        remove { }
    }

    public bool IsWorking => false;

    public void Set(Guid bookId, BookProcessingProgress progress)
    {
        _progress[bookId] = progress;
        ProgressChanged?.Invoke(this, bookId);
    }

    public Task<BookProcessingProgress> GetProgressAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_progress.GetValueOrDefault(bookId, BookProcessingProgress.None));
    }

    public Task<int> RetryFailedAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public void Prioritize(Guid bookId)
    {
        throw new NotSupportedException();
    }
}
