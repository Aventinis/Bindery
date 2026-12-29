using Bindery.Core.Imaging;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>
/// Records the requests it is given and writes a few bytes instead of an image. With a <see cref="Gate"/> it waits
/// for the gate before it finishes and counts how many preparations run at once.
/// </summary>
internal sealed class FakePagePreparer : IPagePreparer
{
    private int _running;

    public List<PagePreparationRequest> Requests { get; } = [];

    /// <summary>When set, every preparation waits until it completes.</summary>
    public TaskCompletionSource? Gate { get; set; }

    /// <summary>The most preparations that ran at the same time.</summary>
    public int MaxRunning { get; private set; }

    public async Task<PreparedPage> PrepareAsync(
        PagePreparationRequest request,
        Stream destination,
        CancellationToken cancellationToken = default)
    {
        var running = Interlocked.Increment(ref _running);
        MaxRunning = Math.Max(MaxRunning, running);

        try
        {
            lock (Requests)
            {
                Requests.Add(request);
            }

            if (Gate is { } gate)
            {
                await gate.Task.WaitAsync(cancellationToken);
            }

            await destination.WriteAsync(new byte[] { 0xFF, 0xD8, 0xFF }, cancellationToken);
        }
        finally
        {
            Interlocked.Decrement(ref _running);
        }

        return new PreparedPage(new PixelSize(3, 4), 1.5, true, 7);
    }
}
