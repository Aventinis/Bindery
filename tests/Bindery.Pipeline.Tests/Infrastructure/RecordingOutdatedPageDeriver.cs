using Bindery.Pipeline.Processing;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>Reports outdated pages for the first <see cref="Batches"/> calls and runs <see cref="OnBatch"/> on each.</summary>
internal sealed class RecordingOutdatedPageDeriver : IOutdatedPageDeriver
{
    private int _calls;

    public int Batches { get; set; }

    public Action? OnBatch { get; set; }

    public int Calls => Volatile.Read(ref _calls);

    public Task<bool> DeriveBatchAsync(CancellationToken cancellationToken = default)
    {
        var call = Interlocked.Increment(ref _calls);
        OnBatch?.Invoke();

        return Task.FromResult(call <= Batches);
    }
}
