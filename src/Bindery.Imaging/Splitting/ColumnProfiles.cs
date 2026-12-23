using Bindery.Imaging.Analysis;

namespace Bindery.Imaging.Splitting;

/// <summary>
/// Per-column measurements of the central band of an image (rows between 15 % and 85 % of the height,
/// which skips the book's top and bottom edges and the background around them).
/// </summary>
/// <param name="Brightness">Mean brightness of each column.</param>
/// <param name="EdgeEnergy">
/// Mean absolute brightness change to the pixel below, per column: high where there are lines of text,
/// low on blank paper. Vertical edges (the fold, page edges, a shadow's slope, two pages of different
/// brightness) change the brightness only horizontally and therefore do not count as text.
/// </param>
internal sealed record ColumnProfiles(double[] Brightness, double[] EdgeEnergy)
{
    private const double BandTop = 0.15;
    private const double BandBottom = 0.85;

    public int Width => Brightness.Length;

    public static ColumnProfiles Measure(LuminanceImage image)
    {
        ArgumentNullException.ThrowIfNull(image);

        var top = (int)(image.Height * BandTop);
        var bottom = Math.Max(top + 1, (int)(image.Height * BandBottom));
        bottom = Math.Min(bottom, image.Height - 1);

        var brightness = new double[image.Width];
        var energy = new double[image.Width];

        for (var y = top; y < bottom; y++)
        {
            AddRow(image, y, brightness, energy);
        }

        var rows = Math.Max(1, bottom - top);

        for (var x = 0; x < image.Width; x++)
        {
            brightness[x] /= rows;
            energy[x] /= rows;
        }

        return new ColumnProfiles(brightness, energy);
    }

    private static void AddRow(LuminanceImage image, int y, double[] brightness, double[] energy)
    {
        for (var x = 0; x < image.Width; x++)
        {
            var value = image[x, y];

            brightness[x] += value;
            energy[x] += Math.Abs(image[x, y + 1] - value);
        }
    }
}
