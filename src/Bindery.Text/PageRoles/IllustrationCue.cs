using Bindery.Core.Ocr;
using Bindery.Text.ReadingOrder;

namespace Bindery.Text.PageRoles;

/// <summary>
/// Recognizes an illustration such as a map: many short labels scattered over the area and no running text.
/// A title page, a cover or a dedication also holds few short lines, but they are set as a column around the
/// middle of the page, so most of them cross it; a list or a poem holds longer lines.
/// </summary>
internal static class IllustrationCue
{
    /// <summary>At least this many pieces of text.</summary>
    private const int MinPieces = 6;

    /// <summary>A line of running text holds at least this many words …</summary>
    private const int RunningTextWords = 4;

    /// <summary>… and spans at least this share of the text's width.</summary>
    private const double RunningTextWidth = 0.5;

    /// <summary>One caption may be running text.</summary>
    private const int MaxRunningTextLines = 1;

    /// <summary>Labels are short: the median piece is at most this many line heights wide.</summary>
    private const double MaxMedianWidth = 4.5;

    /// <summary>At most this share of the pieces crosses the middle of the text.</summary>
    private const double MaxCentredShare = 0.4;

    public static bool IsIllustration(IReadOnlyList<OcrLine> lines, double lineHeight)
    {
        ArgumentNullException.ThrowIfNull(lines);

        if (lines.Count < MinPieces)
        {
            return false;
        }

        var boxes = lines.Select(line => PieceBox.From(line.Bounds)).ToList();
        var left = boxes.Min(box => box.Left);
        var right = boxes.Max(box => box.Right);
        var middle = (left + right) / 2.0;
        var runningText = lines.Count(line => WordCount(line) >= RunningTextWords && line.Bounds.Width >= RunningTextWidth * (right - left));
        var widths = boxes.Select(box => box.Width).Order().ToList();
        var centred = boxes.Count(box => box.Left <= middle && box.Right >= middle);

        return runningText <= MaxRunningTextLines
            && widths[widths.Count / 2] <= MaxMedianWidth * lineHeight
            && centred <= MaxCentredShare * boxes.Count;
    }

    private static int WordCount(OcrLine line)
    {
        return line.Words.Count > 0
            ? line.Words.Count
            : line.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
    }
}
