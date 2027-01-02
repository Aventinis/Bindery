using Android.App;
using Android.Content;
using AndroidX.Core.App;
using Bindery.App.Resources.Strings;

namespace Bindery.App.Processing;

/// <summary>
/// Builds the notification of <see cref="ProcessingForegroundService"/>: the book in progress, a progress bar, a tap
/// that opens the app and a stop action. It keeps the latest status, so the service shows it from its start.
/// </summary>
internal sealed class ProcessingNotification
{
    /// <summary>Id of the notification; the service shows it as its foreground notification.</summary>
    public const int Id = 1001;

    private const string ChannelId = "processing";
    private const int OpenRequestCode = 0;
    private const int StopRequestCode = 1;

    private readonly Lock _lock = new();
    private ProcessingStatus? _status;

    /// <summary>Forgets the last status: a new run starts without a book in progress.</summary>
    public void Reset()
    {
        lock (_lock)
        {
            _status = null;
        }
    }

    /// <summary>Stores <paramref name="status"/> and shows it in place of the current notification.</summary>
    public void Show(Context context, ProcessingStatus status)
    {
        lock (_lock)
        {
            _status = status;
        }

        GetManager(context).Notify(Id, Build(context));
    }

    /// <summary>Builds the notification for the latest status, creating its channel if needed.</summary>
    public Notification Build(Context context)
    {
        ProcessingStatus? status;

        lock (_lock)
        {
            status = _status;
        }

        EnsureChannel(context);

        // The bindings declare every builder result as nullable; the builder mutates itself, so its setters are
        // called as statements and only Build() is checked.
        var builder = new NotificationCompat.Builder(context, ChannelId);
        builder.SetSmallIcon(Resource.Drawable.ic_stat_processing);
        builder.SetContentTitle(status?.BookTitle ?? AppResources.ProcessingNotificationTitle);
        builder.SetContentText(Describe(status));
        builder.SetProgress(status?.Total ?? 0, status?.Completed ?? 0, status is null);
        builder.SetOngoing(true);
        builder.SetOnlyAlertOnce(true);
        builder.SetSilent(true);
        builder.SetShowWhen(false);
        builder.SetCategory(NotificationCompat.CategoryProgress);
        builder.SetForegroundServiceBehavior(NotificationCompat.ForegroundServiceImmediate);
        builder.SetContentIntent(CreateOpenIntent(context));
        builder.AddAction(0, AppResources.ProcessingNotificationStop, CreateStopIntent(context));

        return builder.Build() ?? throw new InvalidOperationException("Building the processing notification failed.");
    }

    private static string Describe(ProcessingStatus? status)
    {
        return status is null
            ? AppResources.ProcessingNotificationStarting
            : string.Format(AppResources.Culture, AppResources.ProcessingNotificationProgress, status.Completed, status.Total);
    }

    private static void EnsureChannel(Context context)
    {
        var manager = GetManager(context);

        if (manager.GetNotificationChannel(ChannelId) is not null)
        {
            return;
        }

        var channel = new NotificationChannel(ChannelId, AppResources.ProcessingChannelName, NotificationImportance.Low)
        {
            Description = AppResources.ProcessingChannelDescription,
        };
        channel.SetShowBadge(false);
        manager.CreateNotificationChannel(channel);
    }

    /// <summary>Brings the app to the front where it was, like its launcher icon.</summary>
    private static PendingIntent CreateOpenIntent(Context context)
    {
        var intent = new Intent(context, typeof(MainActivity));
        intent.SetAction(Intent.ActionMain);
        intent.AddCategory(Intent.CategoryLauncher);
        intent.AddFlags(ActivityFlags.NewTask);

        return PendingIntent.GetActivity(context, OpenRequestCode, intent, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent)
            ?? throw new InvalidOperationException("Creating the intent that opens the app failed.");
    }

    private static PendingIntent CreateStopIntent(Context context)
    {
        var intent = new Intent(context, typeof(ProcessingForegroundService));
        intent.SetAction(ProcessingForegroundService.StopAction);

        return PendingIntent.GetService(context, StopRequestCode, intent, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent)
            ?? throw new InvalidOperationException("Creating the intent that stops processing failed.");
    }

    private static NotificationManager GetManager(Context context)
    {
        return context.GetSystemService(Context.NotificationService) as NotificationManager
            ?? throw new InvalidOperationException("The notification service is not available.");
    }
}
