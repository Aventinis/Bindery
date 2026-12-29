using Android.Util;
using Microsoft.Extensions.Logging;
using AndroidLog = Android.Util.Log;

namespace Bindery.App.Logging;

/// <summary>
/// Writes log entries of one category to the Android log (logcat) under the tag <c>Bindery</c>.
/// The minimum level is a logging filter rule, see <see cref="AndroidLoggingBuilderExtensions"/>.
/// </summary>
internal sealed class AndroidLogLogger(string category) : ILogger
{
    public const string Tag = "Bindery";

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull
    {
        return null;
    }

    public bool IsEnabled(LogLevel logLevel)
    {
        return logLevel != LogLevel.None;
    }

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        if (!IsEnabled(logLevel))
        {
            return;
        }

        var message = $"{category}: {formatter(state, exception)}";

        if (exception is not null)
        {
            message += Environment.NewLine + exception;
        }

        AndroidLog.WriteLine(ToPriority(logLevel), Tag, message);
    }

    private static LogPriority ToPriority(LogLevel logLevel)
    {
        return logLevel switch
        {
            LogLevel.Trace => LogPriority.Verbose,
            LogLevel.Debug => LogPriority.Debug,
            LogLevel.Information => LogPriority.Info,
            LogLevel.Warning => LogPriority.Warn,
            LogLevel.Error => LogPriority.Error,
            _ => LogPriority.Assert,
        };
    }
}
