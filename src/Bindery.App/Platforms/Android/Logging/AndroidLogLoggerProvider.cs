using Microsoft.Extensions.Logging;

namespace Bindery.App.Logging;

/// <summary>
/// Makes the app's log entries visible in logcat (<c>adb logcat -s Bindery</c>); stays on the device.
/// </summary>
internal sealed class AndroidLogLoggerProvider : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName)
    {
        return new AndroidLogLogger(categoryName);
    }

    public void Dispose()
    {
    }
}
