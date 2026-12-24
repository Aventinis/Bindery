using Bindery.Imaging.Analysis;

namespace Bindery.Imaging.Splitting;

/// <summary>
/// Finds the blank strip between the text of the two pages. Text and blank paper are told apart relative to
/// the photo's own text level, not by a fixed threshold: small print photographed from a distance and blurred
/// by the camera has far weaker edges than large print close up.
/// </summary>
internal static class GapCue
{
    // Fractions of the image width.
    private const double SmoothingRadius = 0.006;
    private const double MeasureStart = 0.2;
    private const double MeasureEnd = 0.8;
    private const double SearchStart = 0.3;
    private const double SearchEnd = 0.7;
    private const double TextReach = 0.15;
    private const double MinGapWidth = 0.01;

    /// <summary>The blank paper level is taken as this percentile of the measured columns.</summary>
    private const double BlankPercentile = 0.05;

    /// <summary>The text level is taken as this percentile: most columns of a double page carry text.</summary>
    private const double TextPercentile = 0.8;

    /// <summary>
    /// The photo shows text if the text level is this many times the blank level (plus
    /// <see cref="MinTextContrast"/>); otherwise there is no gap to find.
    /// </summary>
    private const double MinTextRatio = 1.8;

    /// <inheritdoc cref="MinTextRatio"/>
    private const double MinTextContrast = 1;

    /// <summary>Columns below this share of the way from blank to text level count as blank.</summary>
    private const double BlankShare = 0.3;

    /// <summary>Columns above this share of the way from blank to text level count as text.</summary>
    private const double TextShare = 0.6;

    /// <summary>
    /// Returns the blank strip with text on both sides that is closest to the middle of the photo, or
    /// <see langword="null"/> if the photo shows no such strip (no text, a blank page, an illustration).
    /// </summary>
    public static TextGap? Find(double[] edgeEnergy)
    {
        ArgumentNullException.ThrowIfNull(edgeEnergy);

        var text = Smooth(edgeEnergy);
        var (measureStart, measureEnd) = MeasuredRange(text.Length);

        return Classify(text) is { } thresholds ? Closest(text, thresholds, measureStart, measureEnd) : null;
    }

    /// <summary>
    /// Marks the columns without text, where a fold may run; <see langword="null"/> if the photo shows no text
    /// at all, so every column may.
    /// </summary>
    public static bool[]? FindBlankColumns(double[] edgeEnergy)
    {
        ArgumentNullException.ThrowIfNull(edgeEnergy);

        var text = Smooth(edgeEnergy);

        if (Classify(text) is not { } thresholds)
        {
            return null;
        }

        var blank = new bool[text.Length];

        for (var x = 0; x < text.Length; x++)
        {
            blank[x] = text[x] <= thresholds.Blank;
        }

        return blank;
    }

    private static double[] Smooth(double[] edgeEnergy)
    {
        return ProfileMath.Smooth(edgeEnergy, Math.Max(2, (int)Math.Round(SmoothingRadius * edgeEnergy.Length)));
    }

    private static (int Start, int End) MeasuredRange(int width)
    {
        var start = (int)(width * MeasureStart);

        return (start, Math.Max(start + 1, (int)(width * MeasureEnd)));
    }

    /// <summary>The thresholds for blank paper and text, or <see langword="null"/> if the photo shows no text.</summary>
    private static Thresholds? Classify(double[] text)
    {
        var (start, end) = MeasuredRange(text.Length);
        var sorted = text[start..end];
        Array.Sort(sorted);

        var blankLevel = sorted[(int)(sorted.Length * BlankPercentile)];
        var textLevel = sorted[(int)(sorted.Length * TextPercentile)];

        if (textLevel < (blankLevel * MinTextRatio) + MinTextContrast)
        {
            return null;
        }

        return new Thresholds(
            blankLevel + (BlankShare * (textLevel - blankLevel)),
            blankLevel + (TextShare * (textLevel - blankLevel)),
            Math.Max(1, (int)(TextReach * text.Length)));
    }

    private static TextGap? Closest(double[] text, Thresholds thresholds, int measureStart, int measureEnd)
    {
        var width = text.Length;
        var middle = width / 2.0;
        TextGap? best = null;
        var x = (int)(width * SearchStart);

        while (x < (int)(width * SearchEnd))
        {
            if (text[x] > thresholds.Blank)
            {
                x++;
                continue;
            }

            var gap = BlankRun(text, x, thresholds.Blank, measureStart, measureEnd);

            if (IsBetweenPages(text, gap, thresholds) && (best is null || Math.Abs(gap.Centre - middle) < Math.Abs(best.Value.Centre - middle)))
            {
                best = gap;
            }

            x = gap.Right + 1;
        }

        return best;
    }

    /// <summary>The run of blank columns around <paramref name="x"/>, within the measured range.</summary>
    private static TextGap BlankRun(double[] text, int x, double blank, int measureStart, int measureEnd)
    {
        var left = x;
        var right = x;

        while (left - 1 > measureStart && text[left - 1] <= blank)
        {
            left--;
        }

        while (right + 1 < measureEnd && text[right + 1] <= blank)
        {
            right++;
        }

        return new TextGap(left, right);
    }

    private static bool IsBetweenPages(double[] text, TextGap gap, Thresholds thresholds)
    {
        var width = text.Length;

        return gap.Width >= MinGapWidth * width
            && ProfileMath.Max(text, gap.Left - thresholds.Reach, gap.Left - 1) >= thresholds.Text
            && ProfileMath.Max(text, gap.Right + 1, gap.Right + thresholds.Reach) >= thresholds.Text;
    }

    private readonly record struct Thresholds(double Blank, double Text, int Reach);
}
