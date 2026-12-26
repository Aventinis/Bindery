using Bindery.Core.Text;

namespace Bindery.Text.PostProcessing;

/// <summary>
/// What the metrics of a line say about it. All distances are in line heights.
/// </summary>
internal static class LineShape
{
    /// <summary>A line ending at least this far before the column's right edge is short: it ends a paragraph.</summary>
    public const double ShortLineGap = 2.0;

    /// <summary>A line starting at least this far right of the lines around it is indented …</summary>
    public const double MinIndent = 0.8;

    /// <summary>
    /// … and at most this far: a line starting further right is a fragment or set flush right, not the start of
    /// a paragraph.
    /// </summary>
    public const double MaxIndent = 4.0;

    /// <summary>A line at least this many times as tall as the body text around it is set larger.</summary>
    public const double LargeHeight = 1.3;

    /// <summary>A centred line leaves at least this much space on both sides …</summary>
    private const double CentredMargin = 1.5;

    /// <summary>… and its middle lies at most this far from the column's middle.</summary>
    private const double CentredOffset = 1.5;

    /// <summary>A gap of at least this height sets a line apart from the text above or below it.</summary>
    public const double SeparatingGap = 0.8;

    public static bool IsShort(TextLineMetrics metrics)
    {
        return metrics.RightGap >= ShortLineGap;
    }

    public static bool IsCentred(TextLineMetrics metrics)
    {
        return metrics.Indent >= CentredMargin
            && metrics.RightGap >= CentredMargin
            && Math.Abs(metrics.CentreOffset) <= CentredOffset;
    }

}
