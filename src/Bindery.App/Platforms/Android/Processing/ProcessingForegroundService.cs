using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Bindery.Core.Processing;
using Microsoft.Extensions.Logging;

namespace Bindery.App.Processing;

/// <summary>
/// Keeps the app's process alive and in the foreground while pages wait for recognition, so the worker goes on when
/// the user leaves the app or turns the screen off. The worker itself runs in the app as before; this service only
/// holds the notification and a partial wake lock. Started and stopped by <see cref="ProcessingKeepAlive"/>.
/// </summary>
[Service(Exported = false, ForegroundServiceType = ForegroundService.TypeDataSync)]
internal sealed partial class ProcessingForegroundService : Service
{
    /// <summary>Action of the notification's stop button: pauses processing until the app is opened again.</summary>
    public const string StopAction = "io.github.aventinis.bindery.action.STOP_PROCESSING";

    private const string WakeLockTag = "Bindery:processing";

    /// <summary>
    /// The wake lock ends by itself unless a processed page renews it, so a worker stuck on one page can never keep
    /// the phone awake for long.
    /// </summary>
    private static readonly TimeSpan _wakeLockTimeout = TimeSpan.FromMinutes(10);

    private PowerManager.WakeLock? _wakeLock;
    private IBookProcessingService? _processing;

    // Android creates the service itself, so it cannot receive its dependencies through its constructor.
    private static IServiceProvider Services => IPlatformApplication.Current?.Services
        ?? throw new InvalidOperationException("The app's services are not available.");

    private static ILogger Logger => Services.GetRequiredService<ILogger<ProcessingForegroundService>>();

    public override IBinder? OnBind(Intent? intent)
    {
        return null;
    }

    public override void OnCreate()
    {
        base.OnCreate();
        _processing = Services.GetRequiredService<IBookProcessingService>();
        _processing.ProgressChanged += OnProgressChanged;
        _wakeLock = CreateWakeLock();
        RenewWakeLock();
    }

    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        // Android ends the app if a service started with startForegroundService does not call this within seconds,
        // so it comes first, even for the stop action.
        var notification = Services.GetRequiredService<ProcessingNotification>().Build(this);
        StartForeground(ProcessingNotification.Id, notification, ForegroundService.TypeDataSync);

        if (intent?.Action == StopAction)
        {
            LogStopRequested(Logger);
            _ = Services.GetRequiredService<IBackgroundProcessing>().PauseAsync();
            StopSelf();
        }

        // Without the app's start the worker would not run in a restarted process, so the service is not restarted.
        return StartCommandResult.NotSticky;
    }

    /// <summary>Android 15 and newer allow a data sync service six hours a day; processing then goes on unprotected.</summary>
    public override void OnTimeout(int startId, ForegroundService fgsType)
    {
        LogTimedOut(Logger);
        StopSelf();
    }

    public override void OnDestroy()
    {
        if (_processing is not null)
        {
            _processing.ProgressChanged -= OnProgressChanged;
        }

        if (_wakeLock?.IsHeld == true)
        {
            _wakeLock.Release();
        }

        StopForeground(StopForegroundFlags.Remove);
        Services.GetRequiredService<ProcessingKeepAlive>().OnServiceStopped();
        base.OnDestroy();
    }

    private void OnProgressChanged(object? sender, Guid bookId)
    {
        RenewWakeLock();
    }

    private PowerManager.WakeLock CreateWakeLock()
    {
        var power = GetSystemService(PowerService) as PowerManager
            ?? throw new InvalidOperationException("The power service is not available.");
        var wakeLock = power.NewWakeLock(WakeLockFlags.Partial, WakeLockTag)
            ?? throw new InvalidOperationException("Creating the wake lock failed.");

        // Not reference counted: every acquire only moves the timeout.
        wakeLock.SetReferenceCounted(false);

        return wakeLock;
    }

    private void RenewWakeLock()
    {
        _wakeLock?.Acquire((long)_wakeLockTimeout.TotalMilliseconds);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "The user paused processing from the notification.")]
    private static partial void LogStopRequested(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Android ended the processing service's time in the foreground.")]
    private static partial void LogTimedOut(ILogger logger);
}
