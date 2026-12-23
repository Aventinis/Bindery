using Bindery.Imaging.Analysis;
using SkiaSharp;

namespace Bindery.Imaging.Preparation;

/// <summary>
/// Measures the slant of text lines with projection profiles: the dark (ink) pixels are projected onto
/// the vertical axis along every candidate angle; along the angle of the lines the profile alternates most
/// sharply between lines and gaps, which maximises the sum of its squared counts. The angles are searched
/// coarsely, then finely around the best one.
/// </summary>
internal static class SkewEstimator
{
    private const double MaxDegrees = 15;
    private const double CoarseStep = 0.5;
    private const double FineStep = 0.05;

    /// <summary>The page edges and the shadow of the fold are left out of the measurement.</summary>
    private const double EdgeInset = 0.04;

    /// <summary>More ink pixels than this are thinned out evenly; the angle does not get more precise.</summary>
    private const int MaxPoints = 60_000;

    /// <summary>Fewer ink pixels than this are too little text to measure.</summary>
    private const int MinPoints = 500;

    /// <summary>The best angle must beat the typical angle by this factor, or there are no clear lines.</summary>
    private const double MinContrast = 1.15;

    /// <summary>Measures the slant of the text inside <paramref name="area"/>.</summary>
    public static SkewEstimate Estimate(InkMask ink, SKRectI area)
    {
        ArgumentNullException.ThrowIfNull(ink);

        var points = CollectInk(ink, Inset(area));

        if (points.Count < MinPoints)
        {
            return SkewEstimate.None;
        }

        var coarse = Search(points, -MaxDegrees, MaxDegrees, CoarseStep);
        var fine = Search(points, coarse.Degrees - CoarseStep, coarse.Degrees + CoarseStep, FineStep);
        var typical = Median(coarse.Scores);
        var isReliable = typical > 0 && fine.Best / typical >= MinContrast;

        return isReliable ? new SkewEstimate(fine.Degrees, true) : SkewEstimate.None;
    }

    private static SKRectI Inset(SKRectI area)
    {
        var dx = (int)(area.Width * EdgeInset);
        var dy = (int)(area.Height * EdgeInset);

        return new SKRectI(area.Left + dx, area.Top + dy, area.Right - dx, area.Bottom - dy);
    }

    /// <summary>Ink pixels relative to the centre of the area, sampled evenly to at most <see cref="MaxPoints"/>.</summary>
    private static List<(float X, float Y)> CollectInk(InkMask ink, SKRectI area)
    {
        area.Intersect(new SKRectI(0, 0, ink.Width, ink.Height));
        var total = CountInk(ink, area);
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
                if (!ink[x, y])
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

    private static int CountInk(InkMask ink, SKRectI area)
    {
        var count = 0;

        for (var y = area.Top; y < area.Bottom; y++)
        {
            for (var x = area.Left; x < area.Right; x++)
            {
                if (ink[x, y])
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
