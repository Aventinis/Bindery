using Bindery.Core.Imaging;

namespace Bindery.Imaging.Splitting;

/// <summary>
/// Finds the fold in the profiles of a double-page photo from two cues:
/// <list type="bullet">
/// <item><description>
/// <b>Gap</b> (<see cref="GapCue"/>): the inner margins of both pages form a strip without text. A split
/// anywhere inside it cuts no text, so it bounds the search.
/// </description></item>
/// <item><description>
/// <b>Crease</b> (<see cref="CreaseCue"/>): the fold itself, a narrow dark line through the whole band.
/// </description></item>
/// </list>
/// With a gap, a clear crease inside it places the line; without one the middle of the gap is taken. Without
/// a gap (no text, a blank page, an illustration across both pages) only a crease outside the text that stands
/// out clearly counts; otherwise the centre is returned without confidence and the user checks the line.
/// </summary>
internal static class GutterAnalysis
{
    /// <summary>
    /// The crease is only searched in the inner part of a gap: this share of its width is left out on both
    /// sides, where text lines start and end and their ragged edges look like short dark lines.
    /// </summary>
    private const double GapInset = 0.2;

    /// <summary>Crease search range without a gap, as fractions of the image width.</summary>
    private const double SearchStart = 0.25;

    /// <inheritdoc cref="SearchStart"/>
    private const double SearchEnd = 0.75;

    /// <summary>A crease must be at least this deep (brightness levels) to place the line inside a gap.</summary>
    private const double MinCreaseDepth = 2.5;

    /// <summary>A crease inside a gap must score this many times better than any other line in it.</summary>
    private const double MinCreaseLead = 1.5;

    /// <summary>A crease this much deeper than its competitor (brightness levels) reaches full confidence.</summary>
    private const double FullCreaseContrast = 15;

    /// <summary>Confidence of a line on a clear crease inside a gap, before its contrast is added.</summary>
    private const double CreaseInGapConfidence = 0.6;

    /// <summary>
    /// Confidence of the middle of a gap: the line cuts no text, but the fold may lie a little to one side.
    /// </summary>
    private const double GapCentreConfidence = 0.4;

    public static GutterDetection Find(GutterProfiles profiles)
    {
        ArgumentNullException.ThrowIfNull(profiles);

        var gap = GapCue.Find(profiles.EdgeEnergy);

        return gap is { } found ? FindInGap(profiles, found) : FindWithoutGap(profiles);
    }

    private static GutterDetection FindInGap(GutterProfiles profiles, TextGap gap)
    {
        var width = profiles.Width;
        var inset = Math.Max(CreaseCue.Reach(width), (int)(gap.Width * GapInset));
        var start = gap.Left + inset;
        var end = gap.Right - inset;

        if (end >= start)
        {
            var crease = CreaseCue.Find(profiles, start, end);

            if (crease.Score >= MinCreaseDepth && crease.Score >= MinCreaseLead * crease.Competitor)
            {
                var contrast = Math.Clamp((crease.Score - crease.Competitor) / FullCreaseContrast, 0, 1);
                return Detection(crease.X, width, CreaseInGapConfidence + ((1 - CreaseInGapConfidence) * contrast));
            }
        }

        return Detection(gap.Centre, width, GapCentreConfidence);
    }

    private static GutterDetection FindWithoutGap(GutterProfiles profiles)
    {
        var width = profiles.Width;
        var blank = GapCue.FindBlankColumns(profiles.EdgeEnergy);
        var crease = CreaseCue.Find(profiles, (int)(width * SearchStart), Math.Max(0, (int)(width * SearchEnd) - 1), blank);
        var confidence = Math.Clamp((crease.Score - (MinCreaseLead * crease.Competitor)) / FullCreaseContrast, 0, 1);

        return confidence > 0 ? Detection(crease.X, width, confidence) : new GutterDetection(0.5, 0);
    }

    private static GutterDetection Detection(double column, int width, double confidence)
    {
        return new GutterDetection((column + 0.5) / width, confidence);
    }
}
