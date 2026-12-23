using Bindery.Core.Imaging;
using Bindery.Imaging.Analysis;

namespace Bindery.Imaging.Splitting;

/// <summary>
/// Finds the gutter in the column profiles of a double-page photo. Two cues are scored from 0 to 1 per
/// column:
/// <list type="bullet">
/// <item><description>
/// <b>Gap:</b> the inner margins of both pages form a strip without text, with text on both sides.
/// </description></item>
/// <item><description>
/// <b>Shadow:</b> the fold is usually darker than the paper on both sides of it.
/// </description></item>
/// </list>
/// If the image shows text, the gap decides and the shadow only places the line within the gap (dark
/// columns inside the text, e.g. at aligned line starts, are no fold). Without text the shadow decides.
/// Only the middle half of the image is searched, with a slight preference for the centre. Where several
/// neighbouring columns score alike, the middle of them is taken. The confidence is how far the result
/// stands out from the best column outside its hill (the neighbouring columns scoring at least half as well).
/// </summary>
internal static class GutterAnalysis
{
    private const double SearchStart = 0.25;
    private const double SearchEnd = 0.75;

    // Radii as fractions of the image width.
    private const double FoldRadius = 0.006;
    private const double ShadowGap = 0.02;
    private const double ShadowReach = 0.08;
    private const double TextRadius = 0.01;
    private const double TextSearchNear = 0.03;
    private const double TextSearchFar = 0.2;
    private const double CompetitorDistance = 0.03;

    /// <summary>Shadows shallower than this (in brightness levels) are image noise, not a fold.</summary>
    private const double MinShadowDepth = 4;

    /// <summary>A shadow this deep (in brightness levels) scores fully.</summary>
    private const double FullShadowDepth = 30;

    /// <summary>
    /// Edge energy below this means the image shows no text to compare against (paper grain, JPEG noise
    /// and the slope of a shadow stay below it; lines of text reach 15 and more).
    /// </summary>
    private const double MinTextEnergy = 8;

    /// <summary>
    /// A column counts as blank below this share of the strongest text and as text above
    /// <see cref="TextAbove"/>; in between it is partly blank. Thresholds instead of a linear scale make
    /// the gap a flat plateau whose middle does not depend on how strong the text on either side is.
    /// </summary>
    private const double BlankBelow = 0.15;

    /// <inheritdoc cref="BlankBelow"/>
    private const double TextAbove = 0.4;

    /// <summary>
    /// Text on both sides counts fully once the weaker side reaches this share of the strongest text, so it
    /// only gates the gap and does not shift its middle.
    /// </summary>
    private const double FullTextOnBothSides = 0.5;

    /// <summary>Share of the score a gap gets without any shadow.</summary>
    private const double GapWithoutShadow = 0.6;

    /// <summary>Columns scoring within this distance of the best one count as equally good.</summary>
    private const double PlateauTolerance = 0.03;

    /// <summary>The hill around the best column reaches down to this share of its score.</summary>
    private const double HillFloor = 0.5;

    /// <summary>How much less a column at the end of the search range scores than one in the centre.</summary>
    private const double CentrePreference = 0.1;

    public static GutterDetection Find(ColumnProfiles profiles)
    {
        ArgumentNullException.ThrowIfNull(profiles);

        var width = profiles.Width;
        var start = (int)(width * SearchStart);
        var end = Math.Max(start, (int)(width * SearchEnd) - 1);

        var shadow = ScoreShadow(profiles.Brightness, width);
        var gap = ScoreGap(profiles.EdgeEnergy, width, start, end);
        var scores = new double[width];

        for (var x = start; x <= end; x++)
        {
            var score = gap is null ? shadow[x] : gap[x] * (GapWithoutShadow + ((1 - GapWithoutShadow) * shadow[x]));
            scores[x] = score * CentreWeight(x, width);
        }

        return Choose(scores, width, start, end);
    }

    /// <summary>How much darker each column is than the paper on both sides, scaled to 0–1.</summary>
    private static double[] ScoreShadow(double[] brightness, int width)
    {
        var fold = ProfileMath.Smooth(brightness, Radius(FoldRadius, width, 1));
        var prefix = ProfileMath.PrefixSums(brightness);
        var near = Radius(ShadowGap, width, 1);
        var far = Math.Max(near + 1, Radius(ShadowReach, width, 2));
        var scores = new double[width];

        for (var x = 0; x < width; x++)
        {
            var left = ProfileMath.Mean(prefix, x - far, x - near);
            var right = ProfileMath.Mean(prefix, x + near, x + far);

            // The darker side counts, so the edge between a page and a dark background is no fold.
            var depth = Math.Min(left, right) - fold[x];

            scores[x] = depth < MinShadowDepth ? 0 : Math.Min(1, depth / FullShadowDepth);
        }

        return scores;
    }

    /// <summary>
    /// How free of text each column is while having text on both sides, scaled to 0–1; <see langword="null"/>
    /// if the image shows no text.
    /// </summary>
    private static double[]? ScoreGap(double[] edgeEnergy, int width, int start, int end)
    {
        var text = ProfileMath.Smooth(edgeEnergy, Radius(TextRadius, width, 2));
        var reference = ProfileMath.Max(text, start, end);

        if (reference < MinTextEnergy)
        {
            return null;
        }

        var near = Radius(TextSearchNear, width, 1);
        var far = Math.Max(near + 1, Radius(TextSearchFar, width, 2));
        var gap = new double[width];

        for (var x = start; x <= end; x++)
        {
            var blank = (TextAbove - (text[x] / reference)) / (TextAbove - BlankBelow);
            var textLeft = ProfileMath.Max(text, x - far, x - near);
            var textRight = ProfileMath.Max(text, x + near, x + far);
            var textOnBothSides = Math.Min(textLeft, textRight) / (reference * FullTextOnBothSides);

            gap[x] = Math.Clamp(blank, 0, 1) * Math.Clamp(textOnBothSides, 0, 1);
        }

        return gap;
    }

    private static GutterDetection Choose(double[] scores, int width, int start, int end)
    {
        var best = start;

        for (var x = start; x <= end; x++)
        {
            if (scores[x] > scores[best])
            {
                best = x;
            }
        }

        if (scores[best] <= 0)
        {
            return new GutterDetection(0.5, 0);
        }

        var (plateauStart, plateauEnd) = FindRun(scores, best, scores[best] - PlateauTolerance, start, end);
        var (hillStart, hillEnd) = FindRun(scores, best, scores[best] * HillFloor, start, end);
        var middle = (plateauStart + plateauEnd) / 2.0;
        var competitor = BestOutside(scores, hillStart, hillEnd, Radius(CompetitorDistance, width, 1), start, end);

        var splitX = (middle + 0.5) / width;
        var confidence = Math.Clamp(scores[best] - competitor, 0, 1);

        return new GutterDetection(splitX, confidence);
    }

    /// <summary>
    /// The run of neighbouring columns around <paramref name="best"/> scoring at least <paramref name="threshold"/>.
    /// </summary>
    private static (int Start, int End) FindRun(double[] scores, int best, double threshold, int start, int end)
    {
        var left = best;
        var right = best;

        while (left > start && scores[left - 1] >= threshold)
        {
            left--;
        }

        while (right < end && scores[right + 1] >= threshold)
        {
            right++;
        }

        return (left, right);
    }

    private static double BestOutside(double[] scores, int runStart, int runEnd, int distance, int start, int end)
    {
        var competitor = 0.0;

        for (var x = start; x <= end; x++)
        {
            if (x < runStart - distance || x > runEnd + distance)
            {
                competitor = Math.Max(competitor, scores[x]);
            }
        }

        return competitor;
    }

    private static double CentreWeight(int x, int width)
    {
        var offset = Math.Abs(((x + 0.5) / width) - 0.5) / (SearchEnd - 0.5);

        return 1 - (CentrePreference * offset * offset);
    }

    private static int Radius(double fraction, int width, int minimum)
    {
        return Math.Max(minimum, (int)Math.Round(fraction * width));
    }
}
