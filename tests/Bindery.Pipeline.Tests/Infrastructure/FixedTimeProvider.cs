namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>A clock that always shows the same time.</summary>
internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow()
    {
        return now;
    }
}
