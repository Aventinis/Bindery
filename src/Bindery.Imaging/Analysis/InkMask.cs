namespace Bindery.Imaging.Analysis;

/// <summary>
/// Marks the ink (text, lines) of an image: pixels clearly darker than the average of their surroundings
/// (Bradley's adaptive threshold). Unlike one global threshold this copes with uneven light, such as a page
/// that darkens towards the fold. Pixels in mostly dark surroundings are never ink: that keeps the long,
/// straight border between paper and background out, which would otherwise outweigh the text.
/// </summary>
internal sealed class InkMask
{
    /// <summary>A pixel is ink if it is at least this share darker than the mean of its window.</summary>
    private const double DarkerBy = 0.15;

    /// <summary>The window's radius as a share of the image's longer edge; several letters wide.</summary>
    private const double WindowShare = 1.0 / 60;

    private const int MinRadius = 4;

    /// <summary>The paper's brightness is taken as this percentile of all pixels.</summary>
    private const double PaperPercentile = 0.9;

    /// <summary>A pixel is dark if it is below this share of the paper's brightness.</summary>
    private const double DarkShare = 0.5;

    /// <summary>A window with at least this share of dark pixels is background, not paper with text.</summary>
    private const double MaxDarkInWindow = 0.4;

    private readonly bool[] _ink;

    private InkMask(int width, int height, bool[] ink)
    {
        Width = width;
        Height = height;
        _ink = ink;
    }

    public int Width { get; }

    public int Height { get; }

    public bool this[int x, int y] => _ink[(y * Width) + x];

    public static InkMask Create(LuminanceImage image)
    {
        ArgumentNullException.ThrowIfNull(image);

        var darkBelow = image.Percentile(PaperPercentile) * DarkShare;
        var sums = IntegralImage(image, value => value);
        var darkCounts = IntegralImage(image, value => value < darkBelow ? 1 : 0);
        var radius = Math.Max(MinRadius, (int)(Math.Max(image.Width, image.Height) * WindowShare));
        var ink = new bool[image.Width * image.Height];

        for (var y = 0; y < image.Height; y++)
        {
            var top = Math.Max(0, y - radius);
            var bottom = Math.Min(image.Height, y + radius + 1);

            for (var x = 0; x < image.Width; x++)
            {
                var window = new Window(Math.Max(0, x - radius), top, Math.Min(image.Width, x + radius + 1), bottom);
                var area = (double)window.Area;
                var mean = WindowSum(sums, image.Width, window) / area;
                var dark = WindowSum(darkCounts, image.Width, window) / area;

                ink[(y * image.Width) + x] = dark < MaxDarkInWindow && image[x, y] < mean * (1 - DarkerBy);
            }
        }

        return new InkMask(image.Width, image.Height, ink);
    }

    private static double WindowSum(double[] sums, int width, Window window)
    {
        var stride = width + 1;

        return sums[(window.Bottom * stride) + window.Right] - sums[(window.Top * stride) + window.Right]
            - sums[(window.Bottom * stride) + window.Left] + sums[(window.Top * stride) + window.Left];
    }

    /// <summary>
    /// Sum of <paramref name="select"/> over all pixels above and left of every position; one extra row and
    /// column of zeros.
    /// </summary>
    private static double[] IntegralImage(LuminanceImage image, Func<float, double> select)
    {
        var stride = image.Width + 1;
        var sums = new double[stride * (image.Height + 1)];

        for (var y = 0; y < image.Height; y++)
        {
            var rowSum = 0.0;

            for (var x = 0; x < image.Width; x++)
            {
                rowSum += select(image[x, y]);
                sums[((y + 1) * stride) + x + 1] = sums[(y * stride) + x + 1] + rowSum;
            }
        }

        return sums;
    }

    private readonly record struct Window(int Left, int Top, int Right, int Bottom)
    {
        public int Area => (Right - Left) * (Bottom - Top);
    }
}
