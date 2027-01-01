using Bindery.Imaging.Analysis;

namespace Bindery.Imaging.Sharpness;

/// <summary>
/// Measures how wide the edges of the text in a strip of an image are: the distance over which the brightness
/// changes from paper to ink. A sharp photo changes within about 2 pixels; blur spreads the change, a shake only in
/// the direction it moved. The width does not depend on the text's size, its contrast or the light, because every
/// edge is measured against its own contrast.
/// </summary>
/// <remarks>
/// An edge is a pixel whose brightness changes fastest along the row or the column it changes most in. From there
/// the brightness is followed both ways as long as it keeps changing; the change between both ends divided by the
/// steepest step is the edge's width. Only edges with a good part of the strip's contrast between paper and ink
/// count, so the paper's texture and noise stay out. Edges across rows and across columns are measured apart and
/// the worse direction counts. Of each direction the sharper edges decide: pictures and shadows add soft edges to a
/// sharp page, but blur leaves no sharp ones.
/// </remarks>
internal static class EdgeWidths
{
    /// <summary>Pixels kept from the strip's border, so the brightness can be followed far enough everywhere.</summary>
    private const int Border = MaxSteps + 2;

    /// <summary>How far the brightness is followed from an edge, in pixels each way.</summary>
    private const int MaxSteps = 15;

    /// <summary>The paper's brightness is taken as this percentile of the strip …</summary>
    private const double PaperPercentile = 0.9;

    /// <summary>… and the ink's as this one.</summary>
    private const double InkPercentile = 0.01;

    /// <summary>A strip whose paper and ink differ by less than this many brightness levels has no text to measure.</summary>
    private const double MinContrast = 40;

    /// <summary>The steepest step of an edge must reach this share of the strip's contrast …</summary>
    private const double MinStepShare = 0.05;

    /// <summary>… and the whole change across it this share.</summary>
    private const double MinEdgeContrastShare = 0.4;

    /// <summary>A direction with fewer edges than this cannot be judged.</summary>
    private const int MinEdges = 200;

    /// <summary>The width of a direction is this quantile of its edges' widths: the sharper edges decide.</summary>
    private const double WidthQuantile = 0.25;

    /// <summary>
    /// The edge width of the strip from column <paramref name="left"/> to <paramref name="right"/> (exclusive): the
    /// worse of both directions, or <see langword="null"/> if neither shows enough text edges.
    /// </summary>
    public static double? Measure(LuminanceImage image, int left, int right)
    {
        ArgumentNullException.ThrowIfNull(image);

        var strip = new Strip(
            Math.Max(left, 0) + Border,
            Border,
            Math.Min(right, image.Width) - Border,
            image.Height - Border);

        if (strip.Right <= strip.Left || strip.Bottom <= strip.Top)
        {
            return null;
        }

        var contrast = Percentile(image, strip, PaperPercentile) - Percentile(image, strip, InkPercentile);

        if (contrast < MinContrast)
        {
            return null;
        }

        var across = new List<double>();
        var down = new List<double>();
        CollectEdges(image, strip, contrast, across, down);

        var widths = new[] { WidthOf(across), WidthOf(down) }.Where(width => width is not null).ToList();

        return widths.Count == 0 ? null : widths.Max();
    }

    private static void CollectEdges(LuminanceImage image, Strip strip, double contrast, List<double> across, List<double> down)
    {
        for (var y = strip.Top; y < strip.Bottom; y++)
        {
            for (var x = strip.Left; x < strip.Right; x++)
            {
                var stepX = (image[x + 1, y] - image[x - 1, y]) / 2;
                var stepY = (image[x, y + 1] - image[x, y - 1]) / 2;
                var isAcross = Math.Abs(stepX) >= Math.Abs(stepY);
                var direction = isAcross ? new Direction(x, y, 1, 0) : new Direction(x, y, 0, 1);

                if (EdgeWidth(image, direction, contrast) is { } width)
                {
                    (isAcross ? across : down).Add(width);
                }
            }
        }
    }

    /// <summary>The width of the edge at the direction's pixel, or <see langword="null"/> if it is none.</summary>
    private static double? EdgeWidth(LuminanceImage image, Direction direction, double contrast)
    {
        var step = Step(image, direction, 0);

        if (Math.Abs(step) < MinStepShare * contrast)
        {
            return null;
        }

        // Only the steepest point of an edge counts, once.
        if (Math.Abs(Step(image, direction, 1)) > Math.Abs(step) || Math.Abs(Step(image, direction, -1)) >= Math.Abs(step))
        {
            return null;
        }

        var sign = Math.Sign(step);
        var ahead = 0;
        var behind = 0;

        while (ahead < MaxSteps && sign * (direction.At(image, ahead + 1) - direction.At(image, ahead)) > 0)
        {
            ahead++;
        }

        while (behind < MaxSteps && sign * (direction.At(image, -behind) - direction.At(image, -behind - 1)) > 0)
        {
            behind++;
        }

        var change = Math.Abs(direction.At(image, ahead) - direction.At(image, -behind));

        return change < MinEdgeContrastShare * contrast ? null : change / Math.Abs(step);
    }

    /// <summary>The brightness change per pixel at <paramref name="offset"/> pixels along the direction.</summary>
    private static double Step(LuminanceImage image, Direction direction, int offset)
    {
        return (direction.At(image, offset + 1) - direction.At(image, offset - 1)) / 2;
    }

    private static double? WidthOf(List<double> widths)
    {
        if (widths.Count < MinEdges)
        {
            return null;
        }

        widths.Sort();

        return widths[(int)(WidthQuantile * (widths.Count - 1))];
    }

    /// <summary>A percentile of the strip's brightness, from every second pixel of every second row.</summary>
    private static double Percentile(LuminanceImage image, Strip strip, double share)
    {
        var histogram = new int[256];
        var count = 0;

        for (var y = strip.Top; y < strip.Bottom; y += 2)
        {
            for (var x = strip.Left; x < strip.Right; x += 2)
            {
                histogram[Math.Clamp((int)image[x, y], 0, histogram.Length - 1)]++;
                count++;
            }
        }

        var wanted = (long)Math.Ceiling(share * count);
        var seen = 0L;

        for (var level = 0; level < histogram.Length; level++)
        {
            seen += histogram[level];

            if (seen >= wanted)
            {
                return level;
            }
        }

        return histogram.Length - 1;
    }

    /// <summary>The pixels measured: columns <see cref="Left"/> to <see cref="Right"/> and rows <see cref="Top"/> to <see cref="Bottom"/>, exclusive.</summary>
    private readonly record struct Strip(int Left, int Top, int Right, int Bottom);

    /// <summary>A pixel and the axis along which its brightness is followed.</summary>
    private readonly record struct Direction(int X, int Y, int StepX, int StepY)
    {
        public float At(LuminanceImage image, int offset)
        {
            return image[X + (offset * StepX), Y + (offset * StepY)];
        }
    }
}
