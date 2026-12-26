using Bindery.Core.Imaging;
using Bindery.Imaging.Analysis;
using SkiaSharp;

namespace Bindery.Imaging.Preparation;

/// <summary>
/// Analyses a small colour copy of a page: finds the paper, measures the slant of the text on it and the
/// turned rectangle that becomes the prepared page.
/// </summary>
internal static class PageAnalyzer
{
    /// <summary>Text this far outside the page's edges (share of its size) still belongs to the page.</summary>
    private const float TextReach = 0.06f;

    public static PageAnalysis Analyze(SKBitmap page, PagePreparationOptions options)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(options);

        var paper = options.CropToPage ? PaperMask.Find(page) : PaperMask.Whole(page);
        var ink = InkMask.Create(LuminanceImage.FromBitmap(page));
        var text = TextCells.Find(paper, ink);
        var skew = options.Deskew ? SkewEstimator.Estimate(ink, paper, TextOnPage(paper, text)) : SkewEstimate.None;
        var area = PageAreaFinder.Find(paper, text, skew.IsReliable ? skew.Degrees : 0);

        return new PageAnalysis(area, skew, paper.Colour);
    }

    /// <summary>
    /// The text within the page's edges, measured without turning: ink on a cloth or blanket that passes for
    /// paper next to the page stays out of the slant's measurement.
    /// </summary>
    private static SKRectI TextOnPage(PaperMask paper, TextCells text)
    {
        if (!paper.IsFound)
        {
            return text.Bounds;
        }

        var edges = PageEdges.Measure(paper, new TurnedFrame(paper.Width, paper.Height, 0));

        if (edges.IsEmpty)
        {
            return text.Bounds;
        }

        var reach = SKRect.Inflate(edges, edges.Width * TextReach, edges.Height * TextReach);

        return text.BoundsWithin(reach);
    }
}
