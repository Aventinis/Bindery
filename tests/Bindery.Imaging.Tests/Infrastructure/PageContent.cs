namespace Bindery.Imaging.Tests.Infrastructure;

/// <summary>
/// What a synthetic page of <see cref="PageImages"/> shows.
/// </summary>
public enum PageContent
{
    /// <summary>Lines of "words" (dark bars).</summary>
    Text,

    /// <summary>A few filled circles and no lines of text.</summary>
    Picture,

    /// <summary>Nothing but paper.</summary>
    Blank,
}
