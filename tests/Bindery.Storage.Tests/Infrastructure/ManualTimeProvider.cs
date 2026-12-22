namespace Bindery.Storage.Tests.Infrastructure;

/// <summary>
/// A clock that only moves when the test says so.
/// </summary>
internal sealed class ManualTimeProvider(DateTimeOffset start) : TimeProvider
{
    private DateTimeOffset _now = start;

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan duration)
    {
        _now += duration;
    }
}
