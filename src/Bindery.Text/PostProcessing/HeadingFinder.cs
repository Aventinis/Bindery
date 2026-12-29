using Bindery.Core.Text;

namespace Bindery.Text.PostProcessing;

/// <summary>
/// Finds the headings of a page: lines of a short block of their own that are centred or set larger than the
/// body text around them. Sizes are compared with the nearby lines of other blocks, not with the whole page –
/// in a photo taken at an angle the text near the camera looks larger. A line inside a long block is never a
/// heading, however it is indented. A line the text marks as a heading (<see cref="TextLine.IsHeading"/>) is one.
/// </summary>
internal static class HeadingFinder
{
    /// <summary>A block of more lines is running text.</summary>
    private const int MaxHeadingLines = 3;

    /// <summary>The body text around a line is taken from up to this many lines above and below.</summary>
    private const int Neighbourhood = 5;

    /// <summary>Returns for every line of <paramref name="lines"/> whether it is part of a heading.</summary>
    public static bool[] Find(IReadOnlyList<TextLine> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var blockSizes = lines.GroupBy(line => line.Block).ToDictionary(group => group.Key, group => group.Count());
        var headings = new bool[lines.Count];

        for (var index = 0; index < lines.Count; index++)
        {
            var line = lines[index];

            if (line.IsHeading)
            {
                headings[index] = true;
                continue;
            }

            if (line.Metrics is not { } metrics || blockSizes[line.Block] > MaxHeadingLines)
            {
                continue;
            }

            headings[index] = LineShape.IsCentred(metrics) || metrics.Height >= LineShape.LargeHeight * BodyHeight(lines, index);
        }

        return headings;
    }

    /// <summary>The median height of the nearby lines of other blocks; the page's typical height (1) without any.</summary>
    private static double BodyHeight(IReadOnlyList<TextLine> lines, int index)
    {
        var block = lines[index].Block;
        var heights = new List<double>();

        for (var other = Math.Max(0, index - Neighbourhood); other <= Math.Min(lines.Count - 1, index + Neighbourhood); other++)
        {
            if (lines[other].Block != block && lines[other].Metrics is { } metrics)
            {
                heights.Add(metrics.Height);
            }
        }

        if (heights.Count == 0)
        {
            return 1;
        }

        heights.Sort();

        return heights[heights.Count / 2];
    }
}
