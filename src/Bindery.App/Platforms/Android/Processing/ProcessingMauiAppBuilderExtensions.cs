namespace Bindery.App.Processing;

/// <summary>
/// Registers the foreground service that keeps processing alive while the app is in the background.
/// </summary>
public static class ProcessingMauiAppBuilderExtensions
{
    public static MauiAppBuilder UseAndroidProcessingService(this MauiAppBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.AddSingleton<ProcessingNotification>();
        builder.Services.AddSingleton<ProcessingKeepAlive>();

        // Subscribes to the worker's state while the app is built, before the worker first runs.
        builder.Services.AddSingleton<IMauiInitializeService>(GetKeepAlive);

        return builder;
    }

    private static ProcessingKeepAlive GetKeepAlive(IServiceProvider services)
    {
        return services.GetRequiredService<ProcessingKeepAlive>();
    }
}
