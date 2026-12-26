using Bindery.Imaging.Analysis;
using SkiaSharp;

namespace Bindery.Imaging.Preparation;

/// <summary>
/// Measures the slant of text lines with projection profiles: the dark (ink) pixels are projected onto
/// the vertical axis along every candidate angle; along the angle of the lines the profile alternates most
/// sharply between lines and gaps, which maximises the sum of its squared counts. The angles are searched
/// coarsely, then finely around the best one. Only ink on the paper counts, so a patterned background does
/// not take part. A best angle at the end of the searched range is no measurement: the lines may be turned
/// further, or the pattern of something else won.
/// The slant is measured on a band across the whole width of the text at mid height: on a keystoned page,
/// whose lines slant more at one end, that is the slant in the middle, and on a curved page the band follows
/// whole lines. Where the middle shows no clear lines (a heading, a picture), the band moves up or down.
/// A band whose halves find clear but very different lines shows a picture, not text, and is skipped.
/// </summary>
internal static class SkewEstimator
{
    private const double MaxDegrees = 20;
    private const double CoarseStep = 0.5;
    private const double FineStep = 0.05;

    /// <summary>More ink pixels than this are thinned out evenly; the angle does not get more precise.</summary>
    private const int MaxPoints = 60_000;

    /// <summary>Fewer ink pixels than this are too little text to measure.</summary>
    private const int MinPoints = 500;

    /// <summary>The best angle must beat the typical angle by this factor, or there are no clear lines.</summary>
    private const double MinContrast = 1.15;

    /// <summary>The band's height as a share of the text's height.</summary>
    private const double BandShare = 0.25;

    /// <summary>Where the band is tried, as offsets of its middle from the text's middle (share of its height).</summary>
    private static readonly double[] _bandOffsets = [0, -0.15, 0.15, -0.3, 0.3];

    /// <summary>A half band with fewer ink pixels than this holds too little text to compare.</summary>
    private const int MinHalfPoints = 200;

    /// <summary>The halves of a band agree if their angles differ by at most this (a curved line's ends differ).</summary>
    private const double MaxSpread = 6;

    /// <summary>Measures the slant of the text on the <paramref name="paper"/> within <paramref name="text"/>.</summary>
    public static SkewEstimate Estimate(InkMask ink, PaperMask paper, SKRectI text)
    {
        ArgumentNullException.ThrowIfNull(ink);
        ArgumentNullException.ThrowIfNull(paper);

        if (text.IsEmpty)
        {
            return SkewEstimate.None;
        }

        foreach (var offset in _bandOffsets)
        {
            var band = Band(text, offset);
            var estimate = Measure(CollectInk(ink, paper, band), MinPoints);

            if (estimate.IsReliable && HalvesAgree(ink, paper, band))
            {
                return estimate;
            }
        }

        return SkewEstimate.None;
    }

    /// <summary>The band across the text with its middle <paramref name="offset"/> from the text's middle.</summary>
    private static SKRectI Band(SKRectI text, double offset)
    {
        var height = text.Height * BandShare;
        var middle = text.MidY + (offset * text.Height);

        return new SKRectI(text.Left, (int)Math.Round(middle - (height / 2)), text.Right, (int)Math.Round(middle + (height / 2)));
    }

    /// <summary>Whether the left and right half of the band do not find clearly different lines.</summary>
    private static bool HalvesAgree(InkMask ink, PaperMask paper, SKRectI band)
    {
        var left = Measure(CollectInk(ink, paper, new SKRectI(band.Left, band.Top, band.MidX, band.Bottom)), MinHalfPoints);
        var right = Measure(CollectInk(ink, paper, new SKRectI(band.MidX, band.Top, band.Right, band.Bottom)), MinHalfPoints);

        return !left.IsReliable || !right.IsReliable || Math.Abs(left.Degrees - right.Degrees) <= MaxSpread;
    }

    /// <summary>The slant of the lines that <paramref name="points"/> form, if they are clear.</summary>
    private static SkewEstimate Measure(List<(float X, float Y)> points, int minPoints)
    {
        if (points.Count < minPoints)
        {
            return SkewEstimate.None;
        }

        var coarse = Search(points, -MaxDegrees, MaxDegrees, CoarseStep);
        var fine = Search(points, coarse.Degrees - CoarseStep, coarse.Degrees + CoarseStep, FineStep);
        var typical = Median(coarse.Scores);
        var isAtLimit = Math.Abs(coarse.Degrees) >= MaxDegrees - CoarseStep;
        var isReliable = !isAtLimit && typical > 0 && fine.Best / typical >= MinContrast;

        return isReliable ? new SkewEstimate(fine.Degrees, true) : SkewEstimate.None;
    }

    /// <summary>
    /// Ink pixels on the paper relative to the centre of the area, sampled evenly to at most
    /// <see cref="MaxPoints"/>.
    /// </summary>
    private static List<(float X, float Y)> CollectInk(InkMask ink, PaperMask paper, SKRectI area)
    {
        area.Intersect(new SKRectI(0, 0, Math.Min(ink.Width, paper.Width), Math.Min(ink.Height, paper.Height)));
        var total = CountInk(ink, paper, area);
        var step = Math.Max(1.0, (double)total / MaxPoints);
        var centreX = (area.Left + area.Right) / 2f;
        var centreY = (area.Top + area.Bottom) / 2f;
        var points = new List<(float X, float Y)>((int)Math.Min(total, MaxPoints) + 1);
        var next = 0.0;
        var index = 0;

        for (var y = area.Top; y < area.Bottom; y++)
        {
            for (var x = area.Left; x < area.Right; x++)
            {
                if (!ink[x, y] || !paper.ContainsPixel(x, y))
                {
                    continue;
                }

                if (index++ >= next)
                {
                    points.Add((x - centreX, y - centreY));
                    next += step;
                }
            }
        }

        return points;
    }

    private static int CountInk(InkMask ink, PaperMask paper, SKRectI area)
    {
        var count = 0;

        for (var y = area.Top; y < area.Bottom; y++)
        {
            for (var x = area.Left; x < area.Right; x++)
            {
                if (ink[x, y] && paper.ContainsPixel(x, y))
                {
                    count++;
                }
            }
        }

        return count;
    }

    private static (double Degrees, double Best, List<double> Scores) Search(
        List<(float X, float Y)> points,
        double from,
        double to,
        double step)
    {
        var scores = new List<double>();
        var bins = new int[(2 * Radius(points)) + 2];
        var bestDegrees = 0.0;
        var best = double.MinValue;
        var count = (int)Math.Round((to - from) / step);

        for (var index = 0; index <= count; index++)
        {
            var degrees = from + (index * step);
            var score = Score(points, degrees, bins);
            scores.Add(score);

            // Prefer the smaller angle on ties, so a page without slant is not turned.
            if (score > best || (score == best && Math.Abs(degrees) < Math.Abs(bestDegrees)))
            {
                best = score;
                bestDegrees = degrees;
            }
        }

        return (bestDegrees, best, scores);
    }

    /// <summary>Sum of squared counts of the profile along lines rising to the right by <paramref name="degrees"/>.</summary>
    private static double Score(List<(float X, float Y)> points, double degrees, int[] bins)
    {
        var radians = degrees * Math.PI / 180;
        var sin = Math.Sin(radians);
        var cos = Math.Cos(radians);
        var offset = bins.Length / 2;
        Array.Clear(bins);

        foreach (var (x, y) in points)
        {
            // Points on a line that rises to the right keep the same value here.
            var bin = (int)Math.Floor((y * cos) + (x * sin)) + offset;
            bins[bin]++;
        }

        var sum = 0.0;

        foreach (var count in bins)
        {
            sum += (double)count * count;
        }

        return sum;
    }

    /// <summary>The largest distance of a point from the centre, rounded up: no projection reaches further.</summary>
    private static int Radius(List<(float X, float Y)> points)
    {
        var largest = 0.0;

        foreach (var (x, y) in points)
        {
            largest = Math.Max(largest, (x * x) + (y * y));
        }

        return (int)Math.Ceiling(Math.Sqrt(largest)) + 1;
    }

    private static double Median(List<double> values)
    {
        var sorted = values.Order().ToList();

        return sorted.Count == 0 ? 0 : sorted[sorted.Count / 2];
    }
}
