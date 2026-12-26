namespace Bindery.Imaging.Preparation;

/// <summary>
/// Cell colours balanced on the paper's colour: <see cref="Level"/> is the brightness as a share of the
/// paper's (1 = paper), <see cref="Chroma"/> the spread of the balanced channels relative to that brightness
/// (0 = the paper's hue, whatever the light's colour).
/// </summary>
internal sealed class BalancedCells
{
    /// <summary>A channel of the paper darker than this is taken as this, so near-black photos stay stable.</summary>
    private const double MinChannel = 8;

    /// <summary>Brightness below which the chroma is measured as if it were this bright.</summary>
    private const double MinLevelForChroma = 0.05;

    private BalancedCells(double[] level, double[] chroma)
    {
        Level = level;
        Chroma = chroma;
    }

    public double[] Level { get; }

    public double[] Chroma { get; }

    public static BalancedCells Create(CellColour[] cells, CellColour paper)
    {
        ArgumentNullException.ThrowIfNull(cells);

        var level = new double[cells.Length];
        var chroma = new double[cells.Length];
        var red = Math.Max(MinChannel, paper.Red);
        var green = Math.Max(MinChannel, paper.Green);
        var blue = Math.Max(MinChannel, paper.Blue);

        for (var index = 0; index < cells.Length; index++)
        {
            var r = cells[index].Red / red;
            var g = cells[index].Green / green;
            var b = cells[index].Blue / blue;
            var mean = (r + g + b) / 3;
            var spread = Math.Max(r, Math.Max(g, b)) - Math.Min(r, Math.Min(g, b));

            level[index] = mean;
            chroma[index] = spread / Math.Max(MinLevelForChroma, mean);
        }

        return new BalancedCells(level, chroma);
    }
}
