namespace Bindery.Imaging.Preparation;

/// <summary>
/// The measured slant of the text lines of a page.
/// </summary>
/// <param name="Degrees">The slant; positive when the lines rise to the right.</param>
/// <param name="IsReliable">Whether the page shows lines of text clear enough to trust the angle.</param>
internal readonly record struct SkewEstimate(double Degrees, bool IsReliable)
{
    public static SkewEstimate None { get; } = new(0, false);
}
