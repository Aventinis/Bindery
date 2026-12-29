namespace Bindery.Core.Imaging;

/// <summary>
/// Where the gutter (the fold between the two pages) of a double-page photo was found.
/// </summary>
/// <param name="SplitX">
/// Horizontal position of the gutter as a fraction of the upright image's width (0 = left edge, 1 = right edge).
/// </param>
/// <param name="Confidence">
/// How clearly the gutter stands out, from 0 (no evidence, <paramref name="SplitX"/> is the image centre) to 1.
/// </param>
public sealed record GutterDetection(double SplitX, double Confidence);
