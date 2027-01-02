using Bindery.Core.Processing;
using Microsoft.Extensions.Logging;

namespace Bindery.Pipeline.Processing;

/// <inheritdoc cref="IBackgroundProcessing"/>
internal sealed partial class BackgroundProcessing(IPageProcessingWorker worker, ILogger<BackgroundProcessing> logger)
    : IBackgroundProcessing
{
    private readonly Lock _lock = new();
    private CancellationTokenSource? _stop;
    private Task _run = Task.CompletedTask;

    public void Start()
    {
        lock (_lock)
        {
            if (_stop is not null)
            {
                return;
            }

            var stop = new CancellationTokenSource();
            var previous = _run;
            _stop = stop;
            _run = Task.Run(() => RunAfterAsync(previous, stop));
        }
    }

    public Task PauseAsync()
    {
        lock (_lock)
        {
            // The run disposes its own token source once it has stopped.
            _stop?.Cancel();
            _stop = null;

            return _run;
        }
    }

    /// <summary>
    /// Runs the worker once the previous run has stopped, so a quick pause and start never runs it twice at a time.
    /// </summary>
    private async Task RunAfterAsync(Task previous, CancellationTokenSource stop)
    {
        try
        {
            await previous;
            await worker.RunAsync(stop.Token);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            // Paused.
        }
        catch (Exception exception)
        {
            LogFailed(exception);
        }
        finally
        {
            Forget(stop);
            stop.Dispose();
        }
    }

    /// <summary>A run that ended on its own (it failed) must not keep the next start from running the worker.</summary>
    private void Forget(CancellationTokenSource stop)
    {
        lock (_lock)
        {
            if (_stop == stop)
            {
                _stop = null;
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Critical, Message = "Background processing stopped unexpectedly.")]
    private partial void LogFailed(Exception exception);
}
