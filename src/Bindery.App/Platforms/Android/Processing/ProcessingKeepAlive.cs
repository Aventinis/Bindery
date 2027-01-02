using Android.Content;
using AndroidX.Core.Content;
using Bindery.Core.Processing;
using Bindery.Core.Storage;
using Microsoft.Extensions.Logging;

namespace Bindery.App.Processing;

/// <summary>
/// Starts <see cref="ProcessingForegroundService"/> when the worker starts working through waiting pages, keeps its
/// notification up to date and stops it once nothing waits. The worker only starts working after something the user
/// did in the app (a photo, a retry, the app's start), so the service is started while the app is in the foreground,
/// as Android requires.
/// </summary>
internal sealed partial class ProcessingKeepAlive(
    IBookProcessingService processing,
    IBookRepository books,
    ProcessingNotification notification,
    TimeProvider timeProvider,
    ILogger<ProcessingKeepAlive> logger) : IMauiInitializeService
{
    /// <summary>
    /// How long the service stays after the worker ran out of pages. While scanning, the worker often catches up
    /// with the photos; without the delay the notification would come and go with every photo, and the app would
    /// lose its protection in between.
    /// </summary>
    public static readonly TimeSpan StopDelay = TimeSpan.FromSeconds(30);

    private readonly Lock _lock = new();
    private bool _isRunning;
    private CancellationTokenSource? _pendingStop;
    private Guid? _titleBookId;
    private string? _title;

    private static Context Context => Platform.AppContext;

    public void Initialize(IServiceProvider services)
    {
        processing.WorkingChanged += OnWorkingChanged;
        processing.ProgressChanged += OnProgressChanged;
    }

    private void OnWorkingChanged(object? sender, EventArgs e)
    {
        if (processing.IsWorking)
        {
            Start();
        }
        else
        {
            _ = StopLaterAsync();
        }
    }

    private void Start()
    {
        lock (_lock)
        {
            CancelPendingStop();

            if (_isRunning)
            {
                return;
            }

            _isRunning = true;
            notification.Reset();
        }

        try
        {
            ContextCompat.StartForegroundService(Context, CreateIntent());
            LogStarted();
        }
        catch (Java.Lang.IllegalStateException exception)
        {
            // Android 12 and newer refuse while the app is in the background; the worker goes on unprotected.
            lock (_lock)
            {
                _isRunning = false;
            }

            LogStartRefused(exception);
        }
    }

    /// <summary>
    /// Called by the service when it ends for any reason (the stop action, Android's time limit), so the next time
    /// the worker starts working the service is started again.
    /// </summary>
    public void OnServiceStopped()
    {
        lock (_lock)
        {
            _isRunning = false;
        }
    }

    private async Task StopLaterAsync()
    {
        CancellationTokenSource pendingStop;

        // Stopping a service that already ended does nothing, so the stop is scheduled even then.
        lock (_lock)
        {
            CancelPendingStop();
            pendingStop = new CancellationTokenSource();
            _pendingStop = pendingStop;
        }

        try
        {
            await Task.Delay(StopDelay, timeProvider, pendingStop.Token);
        }
        catch (OperationCanceledException)
        {
            // The worker found new pages in time.
            return;
        }
        finally
        {
            pendingStop.Dispose();
        }

        lock (_lock)
        {
            if (_pendingStop != pendingStop)
            {
                return;
            }

            _pendingStop = null;
            _isRunning = false;
        }

        Context.StopService(CreateIntent());
        LogStopped();
    }

    /// <summary>Called with the lock held.</summary>
    private void CancelPendingStop()
    {
        _pendingStop?.Cancel();
        _pendingStop = null;
    }

    private async void OnProgressChanged(object? sender, Guid bookId)
    {
        try
        {
            var progress = await processing.GetProgressAsync(bookId);
            var title = await GetTitleAsync(bookId);
            var status = new ProcessingStatus(title, progress.Completed, progress.Total);

            // Checked and shown under the lock: a notification posted after the service stopped would stay behind.
            lock (_lock)
            {
                if (_isRunning)
                {
                    notification.Show(Context, status);
                }
            }
        }
        catch (Exception exception)
        {
            LogUpdateFailed(exception);
        }
    }

    /// <summary>The title of the book in progress, read again only when the worker moves on to another book.</summary>
    private async Task<string?> GetTitleAsync(Guid bookId)
    {
        if (_titleBookId == bookId)
        {
            return _title;
        }

        var book = await books.GetAsync(bookId);
        _titleBookId = bookId;
        _title = book?.Title;

        return _title;
    }

    private static Intent CreateIntent()
    {
        return new Intent(Context, typeof(ProcessingForegroundService));
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "The processing service was started.")]
    private partial void LogStarted();

    [LoggerMessage(Level = LogLevel.Debug, Message = "The processing service was stopped.")]
    private partial void LogStopped();

    [LoggerMessage(Level = LogLevel.Warning, Message = "Android refused to start the processing service; processing goes on unprotected.")]
    private partial void LogStartRefused(Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Updating the processing notification failed.")]
    private partial void LogUpdateFailed(Exception exception);
}
