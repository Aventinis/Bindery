namespace Bindery.Core.Imaging;

/// <summary>
/// What preparing a page did.
/// </summary>
/// <param name="Size">Size of the written page image.</param>
/// <param name="SkewDegrees">
/// The slant of the text lines that was corrected, in degrees (positive: lines rose to the right);
/// 0 if deskewing was off or no clear slant was found.
/// </param>
/// <param name="IsSkewReliable">Whether the text showed lines clear enough to measure their slant.</param>
/// <param name="Milliseconds">How long the preparation took.</param>
public sealed record PreparedPage(PixelSize Size, double SkewDegrees, bool IsSkewReliable, long Milliseconds);
