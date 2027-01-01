using Bindery.Pipeline.Processing;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>Reports outdated pages for the first <see cref="Batches"/> calls and counts the calls.</summary>
internal sealed class RecordingOutdatedPictureFinder : IOutdatedPictureFinder
{
    private int _calls;

    public int Batches { get; set; }

    public int Calls => Volatile.Read(ref _calls);

    public Task<bool> FindBatchAsync(CancellationToken cancellationToken = default)
    {
        var call = Interlocked.Increment(ref _calls);

        return Task.FromResult(call <= Batches);
    }
}
