using Bindery.Core.Imaging;
using Bindery.Core.Models;

namespace Bindery.Core.Scanning;

/// <summary>
/// How sharp one page of a capture is.
/// </summary>
/// <param name="Side">The page of the capture.</param>
/// <param name="Sharpness">The measurement of the page's part of the photo.</param>
public sealed record PageSharpness(PageSide Side, PartSharpness Sharpness)
{
    /// <summary>
    /// Whether the page is too blurry for reliable text recognition: its text edges are wider than
    /// <see cref="CaptureSharpness.MaxEdgeWidth"/>. A page that could not be measured is never blurry.
    /// </summary>
    public bool IsBlurry => Sharpness.EdgeWidth > CaptureSharpness.MaxEdgeWidth;
}
