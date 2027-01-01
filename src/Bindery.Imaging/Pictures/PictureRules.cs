using Bindery.Core.Ocr;
using Bindery.Imaging.Analysis;

namespace Bindery.Imaging.Pictures;

/// <summary>
/// Decides whether a group of ink cells is a picture. Strict: a picture is large, dense, stands in the text column,
/// and holds little running text – a drawn frame around the text holds the text, a vignette above a chapter title is
/// small, blank paper holds no ink, a finger or a strip of background is small or flat. A page without bright paper –
/// a photo taken with the lens covered or in the dark – holds noise, not pictures.
/// </summary>
internal static class PictureRules
{
    /// <summary>
    /// The paper – the brightness that 90 % of the page's pixels do not exceed – is at least this bright (0 to 255).
    /// Measured: at least 136 on every live page, at most 9 on dark photos.
    /// </summary>
    internal const double MinPaperBrightness = 64;

    private const double PaperPercentile = 0.9;

    /// <summary>A picture covers at least this share of the page.</summary>
    internal const double MinAreaShare = 0.1;

    /// <summary>A picture is at least this share of the text column wide.</summary>
    internal const double MinWidthShare = 0.5;

    /// <summary>A picture is at least this many lines high.</summary>
    internal const double MinLines = 5;

    /// <summary>At least this share of a picture's cells hold ink.</summary>
    internal const double MinDensity = 0.28;

    /// <summary>At least this share of a picture's width lies in the text column.</summary>
    internal const double MinColumnShare = 0.5;

    /// <summary>
    /// A picture's box may hold lines of running text for at most this share of its height – the text that flows
    /// around it – and always one (a caption set into it). A frame drawn around the text holds nearly all of it.
    /// </summary>
    internal const double MaxRunningShare = 0.2;

    /// <summary>Whether the page shows paper bright enough to hold pictures.</summary>
    public static bool HasPaper(LuminanceImage image)
    {
        ArgumentNullException.ThrowIfNull(image);

        return image.Percentile(PaperPercentile) >= MinPaperBrightness;
    }

    /// <summary>Whether <paramref name="box"/> of <paramref name="page"/> is a picture.</summary>
    public static bool IsPicture(CellBox box, PicturePage page)
    {
        ArgumentNullException.ThrowIfNull(page);

        var grid = page.Grid;
        var cell = grid.CellSize / page.Scale;
        var (left, right) = (box.Left * cell, (box.Right + 1) * cell);
        var (top, bottom) = (box.Top * cell, (box.Bottom + 1) * cell);
        var columnLeft = page.Column?.Left ?? 0;
        var columnWidth = page.Column?.Width ?? (grid.Columns * cell);

        return (double)box.Columns * box.Rows / (grid.Columns * grid.Rows) >= MinAreaShare
            && right - left >= MinWidthShare * columnWidth
            && bottom - top >= MinLines * page.LineHeight
            && box.Density >= MinDensity
            && Overlap(left, right, columnLeft, columnLeft + columnWidth) >= MinColumnShare * (right - left)
            && RunningLinesInside(page.Lines, left, top, right, bottom) <= Math.Max(1, MaxRunningShare * (bottom - top) / page.LineHeight);
    }

    private static double Overlap(double left, double right, double otherLeft, double otherRight)
    {
        return Math.Max(0, Math.Min(right, otherRight) - Math.Max(left, otherLeft));
    }

    private static int RunningLinesInside(IReadOnlyList<OcrLine> lines, double left, double top, double right, double bottom)
    {
        return lines.Count(line => TextColumn.IsRunningText(line) && IsInside(line.Bounds, left, top, right, bottom));
    }

    private static bool IsInside(OcrBoundingBox bounds, double left, double top, double right, double bottom)
    {
        var x = bounds.Left + (bounds.Width / 2.0);
        var y = bounds.Top + (bounds.Height / 2.0);

        return x >= left && x <= right && y >= top && y <= bottom;
    }
}
