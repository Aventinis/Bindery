namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>
/// A clock whose timers fire right away, so retry delays do not slow tests down.
/// </summary>
internal sealed class ImmediateTimeProvider : TimeProvider
{
    public int TimersCreated { get; private set; }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        TimersCreated++;

        return System.CreateTimer(callback, state, TimeSpan.Zero, Timeout.InfiniteTimeSpan);
    }
}
