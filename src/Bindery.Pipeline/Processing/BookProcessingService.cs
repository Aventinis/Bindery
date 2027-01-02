using Bindery.Core.Processing;
using Bindery.Core.Storage;

namespace Bindery.Pipeline.Processing;

/// <inheritdoc cref="IBookProcessingService"/>
internal sealed class BookProcessingService(IPageProcessingRepository queue, ProcessingSignal signal) : IBookProcessingService
{
    public event EventHandler<Guid>? ProgressChanged
    {
        add => signal.ProgressChanged += value;
        remove => signal.ProgressChanged -= value;
    }

    public event EventHandler? WorkingChanged
    {
        add => signal.WorkingChanged += value;
        remove => signal.WorkingChanged -= value;
    }

    public bool IsWorking => signal.IsWorking;

    public Task<BookProcessingProgress> GetProgressAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        return queue.GetProgressAsync(bookId, cancellationToken);
    }

    public async Task<int> RetryFailedAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        var retried = await queue.RetryFailedAsync(bookId, cancellationToken);

        if (retried > 0)
        {
            signal.ReportProgress(bookId);
            signal.Wake();
        }

        return retried;
    }

    public void Prioritize(Guid bookId)
    {
        signal.Prefer(bookId);
        signal.Wake();
    }
}
