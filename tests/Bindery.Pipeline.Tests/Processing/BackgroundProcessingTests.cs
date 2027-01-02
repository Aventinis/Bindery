using Bindery.Core.Processing;
using Bindery.Pipeline.Processing;
using Microsoft.Extensions.Logging.Abstractions;

namespace Bindery.Pipeline.Tests.Processing;

public sealed class BackgroundProcessingTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(10);

    private readonly BlockingWorker _worker = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Start_RunsTheWorkerOnce()
    {
        var processing = CreateProcessing();

        processing.Start();
        processing.Start();
        await _worker.WaitForRunsAsync(1);
        await processing.PauseAsync().WaitAsync(_timeout, Token);

        Assert.Equal(1, _worker.Runs);
    }

    [Fact]
    public async Task PauseAsync_StopsTheWorker()
    {
        var processing = CreateProcessing();
        processing.Start();
        await _worker.WaitForRunsAsync(1);

        await processing.PauseAsync().WaitAsync(_timeout, Token);

        Assert.Equal(1, _worker.Stopped);
    }

    [Fact]
    public async Task Start_AfterPauseRunsTheWorkerAgainOnceTheFirstRunHasStopped()
    {
        var processing = CreateProcessing();
        processing.Start();
        await _worker.WaitForRunsAsync(1);

        _ = processing.PauseAsync();
        processing.Start();
        await _worker.WaitForRunsAsync(2);
        await processing.PauseAsync().WaitAsync(_timeout, Token);

        Assert.Equal(2, _worker.Runs);
        Assert.Equal(1, _worker.MostAtATime);
    }

    [Fact]
    public async Task PauseAsync_WithoutStartCompletesAtOnce()
    {
        var processing = CreateProcessing();

        await processing.PauseAsync().WaitAsync(_timeout, Token);

        Assert.Equal(0, _worker.Runs);
    }

    [Fact]
    public async Task Start_AfterTheWorkerFailedRunsItAgain()
    {
        _worker.FailFirstRun = true;
        var processing = CreateProcessing();
        processing.Start();
        await _worker.WaitForRunsAsync(1);

        // The failed run finishes shortly after the worker returned; from then on a start runs the worker again.
        await WaitUntilAsync(() => StartAndCheckRuns(processing, 2));
        await processing.PauseAsync().WaitAsync(_timeout, Token);

        Assert.Equal(2, _worker.Runs);
    }

    private bool StartAndCheckRuns(BackgroundProcessing processing, int runs)
    {
        processing.Start();

        return _worker.Runs >= runs;
    }

    private BackgroundProcessing CreateProcessing()
    {
        return new BackgroundProcessing(_worker, NullLogger<BackgroundProcessing>.Instance);
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow + _timeout;

        while (!condition())
        {
            Assert.True(DateTime.UtcNow < deadline, "The condition was not met in time.");
            await Task.Delay(10, Token);
        }
    }

    /// <summary>Runs until cancelled (or fails at once if asked to) and counts its runs.</summary>
    private sealed class BlockingWorker : IPageProcessingWorker
    {
        private readonly Lock _lock = new();
        private int _running;

        public int Runs { get; private set; }

        public int Stopped { get; private set; }

        public int MostAtATime { get; private set; }

        public bool FailFirstRun { get; set; }

        public async Task RunAsync(CancellationToken cancellationToken)
        {
            bool fail;

            lock (_lock)
            {
                Runs++;
                _running++;
                MostAtATime = Math.Max(MostAtATime, _running);
                fail = FailFirstRun && Runs == 1;
            }

            try
            {
                if (fail)
                {
                    throw new InvalidOperationException("The worker failed.");
                }

                await Task.Delay(Timeout.Infinite, cancellationToken);
            }
            finally
            {
                lock (_lock)
                {
                    _running--;
                    Stopped++;
                }
            }
        }

        public async Task WaitForRunsAsync(int runs)
        {
            await WaitUntilAsync(() => Runs >= runs);
        }
    }
}
