using Bindery.Imaging.Analysis;

namespace Bindery.Imaging.Splitting;

/// <summary>
/// Finds the crease of the fold: a narrow line darker than the paper right next to it on both sides. Pages of
/// a book lying flat show no broad shadow, but the crease is still there, often with one page brighter than
/// the other. Each stripe of the band is measured on its own and a line may be slightly tilted; a line scores
/// by what most stripes agree on, so text, a finger or a drawing in a few stripes does not count.
/// </summary>
internal static class CreaseCue
{
    // Fractions of the image width: the paper next to the crease is compared from NearSide to FarSide away.
    private const double NearSide = 0.003;
    private const double FarSide = 0.012;

    /// <summary>Lines elsewhere in the range must be at least this far away to compete (fraction of the width).</summary>
    private const double CompetitorDistance = 0.02;

    /// <summary>Largest tilt of the fold that is searched for, in degrees.</summary>
    private const double MaxTiltDegrees = 2;

    /// <summary>
    /// The weakest stripes are left out of a line's score (a quarter of them): they may lie on background,
    /// under a finger or on the book's edge.
    /// </summary>
    private const int IgnoredStripes = GutterProfiles.StripeCount / 4;

    /// <summary>How far the crease measurement reaches to the side, in columns.</summary>
    public static int Reach(int width)
    {
        return Math.Max(Near(width) + 3, (int)Math.Round(FarSide * width));
    }

    /// <summary>
    /// Returns the most crease-like line whose column at mid height lies from <paramref name="start"/> to
    /// <paramref name="end"/> and, if <paramref name="allowed"/> is given, is marked there (a fold never runs
    /// through text).
    /// </summary>
    public static CreaseCandidate Find(GutterProfiles profiles, int start, int end, bool[]? allowed = null)
    {
        ArgumentNullException.ThrowIfNull(profiles);

        var width = profiles.Width;
        var depths = profiles.StripeBrightness.Select(brightness => MeasureDepths(brightness, width)).ToArray();
        var slopes = Slopes(profiles.StripeOffsets);
        var scores = new double[width];
        var best = start;

        for (var x = start; x <= end; x++)
        {
            if (allowed is not null && !allowed[x])
            {
                continue;
            }

            scores[x] = BestLineThrough(depths, profiles.StripeOffsets, slopes, x);

            if (scores[x] > scores[best])
            {
                best = x;
            }
        }

        var competitor = BestOutside(scores, best, (int)Math.Round(CompetitorDistance * width), start, end);

        return new CreaseCandidate(best, scores[best], competitor);
    }

    private static int Near(int width)
    {
        return Math.Max(2, (int)Math.Round(NearSide * width));
    }

    /// <summary>How much darker each column is than the darker of the paper strips beside it, never negative.</summary>
    private static double[] MeasureDepths(double[] brightness, int width)
    {
        var smoothed = ProfileMath.Smooth(brightness, 1);
        var prefix = ProfileMath.PrefixSums(smoothed);
        var near = Near(width);
        var far = Reach(width);
        var depths = new double[width];

        for (var x = far; x < width - far; x++)
        {
            var left = ProfileMath.Mean(prefix, x - far, x - near);
            var right = ProfileMath.Mean(prefix, x + near, x + far);

            depths[x] = Math.Max(0, Math.Min(left, right) - smoothed[x]);
        }

        return depths;
    }

    /// <summary>
    /// The tilts to try, as columns per row: from <see cref="MaxTiltDegrees"/> one way to the other, in steps
    /// that move the outermost stripe by about one column.
    /// </summary>
    private static double[] Slopes(double[] offsets)
    {
        var maxSlope = Math.Tan(MaxTiltDegrees * Math.PI / 180);
        var steps = Math.Max(1, (int)Math.Ceiling(maxSlope * offsets.Max(Math.Abs)));
        var slopes = new double[(2 * steps) + 1];

        for (var step = -steps; step <= steps; step++)
        {
            slopes[step + steps] = maxSlope * step / steps;
        }

        return slopes;
    }

    /// <summary>The best score of the lines through column <paramref name="x"/> at mid height, over all tilts.</summary>
    private static double BestLineThrough(double[][] depths, double[] offsets, double[] slopes, int x)
    {
        var best = 0.0;

        foreach (var slope in slopes)
        {
            best = Math.Max(best, ScoreLine(depths, offsets, x, slope));
        }

        return best;
    }

    /// <summary>The mean crease depth along a line, leaving out its weakest stripes.</summary>
    private static double ScoreLine(double[][] depths, double[] offsets, int x, double slope)
    {
        var values = new double[depths.Length];

        for (var stripe = 0; stripe < depths.Length; stripe++)
        {
            var column = (int)Math.Round(x + (slope * offsets[stripe]));
            values[stripe] = DepthNear(depths[stripe], column);
        }

        Array.Sort(values);

        return values.Skip(IgnoredStripes).Average();
    }

    /// <summary>The deepest value at a column or its direct neighbours, which absorbs rounding of tilted lines.</summary>
    private static double DepthNear(double[] depths, int column)
    {
        var best = 0.0;

        for (var x = column - 1; x <= column + 1; x++)
        {
            if (x >= 0 && x < depths.Length)
            {
                best = Math.Max(best, depths[x]);
            }
        }

        return best;
    }

    private static double BestOutside(double[] scores, int best, int distance, int start, int end)
    {
        var competitor = 0.0;

        for (var x = start; x <= end; x++)
        {
            if (Math.Abs(x - best) > distance)
            {
                competitor = Math.Max(competitor, scores[x]);
            }
        }

        return competitor;
    }
}
