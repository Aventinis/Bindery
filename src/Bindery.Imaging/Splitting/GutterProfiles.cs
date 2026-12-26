using Bindery.Imaging.Analysis;

namespace Bindery.Imaging.Splitting;

/// <summary>
/// Measurements of the central band of a double-page photo (rows between 15 % and 85 % of the height, which
/// skips most of the background above and below the book), taken in one pass over the image.
/// </summary>
internal sealed class GutterProfiles
{
    private const double BandTop = 0.15;
    private const double BandBottom = 0.85;

    /// <summary>
    /// The band is cut into this many horizontal stripes. A fold runs through all of them; text, fingers and
    /// drawings only through some, which is how the crease cue tells them apart.
    /// </summary>
    internal const int StripeCount = 8;

    private GutterProfiles(double[] edgeEnergy, double[][] stripeBrightness, double[] stripeOffsets)
    {
        EdgeEnergy = edgeEnergy;
        StripeBrightness = stripeBrightness;
        StripeOffsets = stripeOffsets;
    }

    public int Width => EdgeEnergy.Length;

    /// <summary>
    /// Mean absolute brightness change to the pixel below, per column of the whole band: high where there are
    /// lines of text, low on blank paper. Vertical edges (the fold, page edges, a shadow's slope) change the
    /// brightness only horizontally and therefore do not count as text.
    /// </summary>
    public double[] EdgeEnergy { get; }

    /// <summary>Mean brightness of each column, per stripe from top to bottom.</summary>
    public double[][] StripeBrightness { get; }

    /// <summary>Vertical distance of each stripe's centre from the middle of the band, in pixels.</summary>
    public double[] StripeOffsets { get; }

    public static GutterProfiles Measure(LuminanceImage image)
    {
        ArgumentNullException.ThrowIfNull(image);

        var top = (int)(image.Height * BandTop);
        var bottom = Math.Min(image.Height - 1, Math.Max(top + StripeCount, (int)(image.Height * BandBottom)));
        var middle = (top + bottom) / 2.0;
        var energy = new double[image.Width];
        var stripes = new double[StripeCount][];
        var offsets = new double[StripeCount];

        for (var stripe = 0; stripe < StripeCount; stripe++)
        {
            var first = top + ((bottom - top) * stripe / StripeCount);
            var last = top + ((bottom - top) * (stripe + 1) / StripeCount);

            stripes[stripe] = MeasureStripe(image, first, last, energy);
            offsets[stripe] = ((first + last) / 2.0) - middle;
        }

        Divide(energy, Math.Max(1, bottom - top));

        return new GutterProfiles(energy, stripes, offsets);
    }

    /// <summary>Returns the stripe's column brightness and adds its rows' edge energy to <paramref name="energy"/>.</summary>
    private static double[] MeasureStripe(LuminanceImage image, int first, int last, double[] energy)
    {
        var brightness = new double[image.Width];

        for (var y = first; y < last; y++)
        {
            for (var x = 0; x < image.Width; x++)
            {
                var value = image[x, y];

                brightness[x] += value;
                energy[x] += Math.Abs(image[x, y + 1] - value);
            }
        }

        Divide(brightness, Math.Max(1, last - first));

        return brightness;
    }

    private static void Divide(double[] values, int divisor)
    {
        for (var index = 0; index < values.Length; index++)
        {
            values[index] /= divisor;
        }
    }
}
