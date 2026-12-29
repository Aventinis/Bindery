using Microsoft.Extensions.Logging;

namespace Bindery.App.Logging;

/// <summary>
/// Adds the logcat logger.
/// </summary>
public static class AndroidLoggingBuilderExtensions
{
    /// <param name="builder">The logging builder.</param>
    /// <param name="minimumLevel">Entries below this level are not written.</param>
    public static ILoggingBuilder AddAndroidLog(this ILoggingBuilder builder, LogLevel minimumLevel)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.AddProvider(new AndroidLogLoggerProvider());

        // A provider rule takes precedence over the global minimum level (Information by default).
        builder.AddFilter<AndroidLogLoggerProvider>(null, minimumLevel);

        return builder;
    }
}
