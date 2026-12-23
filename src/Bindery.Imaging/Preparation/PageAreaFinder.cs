using Bindery.Imaging.Analysis;
using SkiaSharp;

namespace Bindery.Imaging.Preparation;

/// <summary>
/// Finds the paper in a photo of a page by removing background from the edges inwards: columns and rows
/// that are mostly far darker than the paper (table, the book's cover, a dark gap). It is deliberately
/// cautious: paper in shadow, e.g. towards the fold, is much brighter than background and is kept, so the
/// crop never cuts into text.
/// </summary>
internal static class PageAreaFinder
{
    /// <summary>The paper's brightness is taken as this percentile of all pixels.</summary>
    private const double PaperPercentile = 0.9;

    /// <summary>A pixel is background if it is darker than this share of the paper's brightness.</summary>
    private const double BackgroundShare = 0.5;

    /// <summary>A column or row is background if at least this share of its pixels is.</summary>
    private const double MinBackgroundShare = 0.5;

    /// <summary>A page narrower or lower than this share of the photo is a misdetection; the whole photo is kept.</summary>
    private const double MinPageShare = 0.3;

    /// <summary>Returns the page area in the image's pixel coordinates; the whole image if none is clear.</summary>
    public static SKRectI Find(LuminanceImage image)
    {
        ArgumentNullException.ThrowIfNull(image);

        var whole = new SKRectI(0, 0, image.Width, image.Height);
        var threshold = (float)(image.Percentile(PaperPercentile) * BackgroundShare);

        var columns = BackgroundShares(image, threshold, whole, byColumn: true);
        var (left, right) = InnerRange(columns);
        var rows = BackgroundShares(image, threshold, new SKRectI(left, 0, right, image.Height), byColumn: false);
        var (top, bottom) = InnerRange(rows);

        var area = new SKRectI(left, top, right, bottom);
        var isPlausible = area.Width >= image.Width * MinPageShare && area.Height >= image.Height * MinPageShare;

        return isPlausible ? area : whole;
    }

    private static double[] BackgroundShares(LuminanceImage image, float threshold, SKRectI area, bool byColumn)
    {
        var shares = new double[byColumn ? image.Width : image.Height];
        var count = byColumn ? area.Height : area.Width;

        for (var y = area.Top; y < area.Bottom; y++)
        {
            for (var x = area.Left; x < area.Right; x++)
            {
                if (image[x, y] < threshold)
                {
                    shares[byColumn ? x : y]++;
                }
            }
        }

        for (var index = 0; index < shares.Length; index++)
        {
            shares[index] /= Math.Max(1, count);
        }

        return shares;
    }

    /// <summary>The range left after removing background entries from both ends.</summary>
    private static (int Start, int End) InnerRange(double[] shares)
    {
        var start = 0;
        var end = shares.Length;

        while (start < end && shares[start] >= MinBackgroundShare)
        {
            start++;
        }

        while (end > start && shares[end - 1] >= MinBackgroundShare)
        {
            end--;
        }

        return end > start ? (start, end) : (0, shares.Length);
    }
}
