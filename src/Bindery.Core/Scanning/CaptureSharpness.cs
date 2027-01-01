using Bindery.Core.Models;

namespace Bindery.Core.Scanning;

/// <summary>
/// How sharp the pages of a capture are; the one rule which pages count as blurry (<see cref="PageSharpness.IsBlurry"/>).
/// </summary>
/// <param name="CaptureId">The capture checked.</param>
/// <param name="Pages">Its pages in reading order; empty if the photo could not be measured.</param>
public sealed record CaptureSharpness(Guid CaptureId, IReadOnlyList<PageSharpness> Pages)
{
    /// <summary>
    /// The widest text edges (<see cref="Imaging.PartSharpness.EdgeWidth"/>) a page may have before it counts as
    /// blurry. Calibrated in #55 on benchmark and live captures blurred step by step: no sharp page of 63 lies above
    /// it (the widest, pages with pictures, reach 4.4), while blur that raises the recognition error rate clearly
    /// (Gaussian σ 3 px in the photo: benchmark CER 2.7 % → 4.5 %) lies above it on 60 of 63 pages. Slight blur that
    /// costs less is not reported, so the hint stays rare.
    /// </summary>
    public const double MaxEdgeWidth = 4.5;

    /// <summary>The pages that are too blurry for reliable text recognition, in reading order.</summary>
    public IReadOnlyList<PageSide> BlurrySides => [.. Pages.Where(page => page.IsBlurry).Select(page => page.Side)];

    /// <summary>Whether at least one page is too blurry.</summary>
    public bool IsBlurry => Pages.Any(page => page.IsBlurry);
}
