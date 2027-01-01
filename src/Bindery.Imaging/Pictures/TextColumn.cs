using Bindery.Core.Ocr;

namespace Bindery.Imaging.Pictures;

/// <summary>
/// Where the running text of a page stands, in pixels of the layout: the column its full lines span and how high a
/// line is. A page without running text has no column.
/// </summary>
/// <param name="Left">Left edge of the column.</param>
/// <param name="Right">Right edge of the column.</param>
/// <param name="LineHeight">The median height of a line.</param>
internal readonly record struct TextColumn(double Left, double Right, double LineHeight)
{
    /// <summary>A line of running text holds at least this many words …</summary>
    private const int RunningTextWords = 4;

    /// <summary>… and was recognized with at least this confidence; lines read into a drawing fall below it.</summary>
    private const double RunningTextConfidence = 0.6;

    /// <summary>The column's edges are these percentiles of the running lines' edges, so one odd line does not widen it.</summary>
    private const double EdgePercentile = 0.1;

    public double Width => Right - Left;

    /// <summary>The column of <paramref name="lines"/>; <see langword="null"/> without running text.</summary>
    public static TextColumn? Of(IReadOnlyList<OcrLine> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var running = lines.Where(IsRunningText).ToList();

        if (running.Count == 0)
        {
            return null;
        }

        var lefts = running.Select(line => (double)line.Bounds.Left).Order().ToList();
        var rights = running.Select(line => (double)line.Bounds.Right).Order().ToList();
        var heights = lines.Select(line => (double)line.Bounds.Height).Order().ToList();

        return new TextColumn(
            lefts[(int)(EdgePercentile * (lefts.Count - 1))],
            rights[(int)Math.Ceiling((1 - EdgePercentile) * (rights.Count - 1))],
            heights[heights.Count / 2]);
    }

    /// <summary>Whether <paramref name="line"/> looks like a line of running text rather than a label or noise.</summary>
    public static bool IsRunningText(OcrLine line)
    {
        ArgumentNullException.ThrowIfNull(line);

        var words = line.Words.Count > 0
            ? line.Words.Count
            : line.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;

        return words >= RunningTextWords && (line.Confidence ?? 1) >= RunningTextConfidence;
    }
}
