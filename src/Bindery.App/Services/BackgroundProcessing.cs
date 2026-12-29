using Bindery.Core.Processing;
using Microsoft.Extensions.Logging;

namespace Bindery.App.Services;

/// <summary>
/// Runs the page processing worker in the background for as long as the app lives. Android may end the
/// process when the app is in the background; the worker resumes at the next start.
/// </summary>
public sealed partial class BackgroundProcessing(IPageProcessingWorker worker, ILogger<BackgroundProcessing> logger)
{
    private readonly CancellationTokenSource _stop = new();
    private int _started;

    /// <summary>Starts the worker; later calls do nothing.</summary>
    public void Start()
    {
        if (Interlocked.Exchange(ref _started, 1) == 1)
        {
            return;
        }

        _ = Task.Run(RunAsync);
    }

    private async Task RunAsync()
    {
        try
        {
            await worker.RunAsync(_stop.Token);
        }
        catch (Exception exception)
        {
            LogFailed(exception);
        }
    }

    [LoggerMessage(Level = LogLevel.Critical, Message = "Background processing stopped unexpectedly.")]
    private partial void LogFailed(Exception exception);
}
