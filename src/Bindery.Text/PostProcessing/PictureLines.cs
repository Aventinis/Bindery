using Bindery.Core.Models;
using Bindery.Core.Ocr;
using Bindery.Core.Text;

namespace Bindery.Text.PostProcessing;

/// <summary>
/// Separates the text within the pictures of a page (#92) from its running text. A line whose middle lies within a
/// picture is left out unless it reads like running text – enough words, read with confidence –, so the labels of a
/// map or the lettering of a drawing stay out of the book while text that runs beside or into a picture is kept. In
/// doubt a line stays.
/// </summary>
internal static class PictureLines
{
    /// <summary>A line needs this many words to count as running text.</summary>
    public const int RunningTextWords = 4;

    /// <summary>A line needs this confidence to count as running text; a line without one counts as read.</summary>
    public const double RunningTextConfidence = 0.6;

    /// <summary>The pictures that count: those not dismissed, from top to bottom.</summary>
    public static List<PagePicture> Shown(IReadOnlyList<PagePicture>? pictures)
    {
        return pictures is null
            ? []
            : [.. pictures.Where(picture => !picture.IsDismissed).OrderBy(picture => picture.Region.Top)];
    }

    /// <summary>
    /// Returns <paramref name="layout"/> without the lines within <paramref name="pictures"/> that are not running text,
    /// and those lines in reading order; the layout itself if there are none.
    /// </summary>
    public static (OcrResult Layout, IReadOnlyList<OcrLine> Removed) Remove(OcrResult layout, IReadOnlyList<PagePicture> pictures)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(pictures);

        if (pictures.Count == 0 || layout.ImageWidth <= 0 || layout.ImageHeight <= 0)
        {
            return (layout, []);
        }

        var removed = new List<OcrLine>();
        var blocks = new List<OcrBlock>(layout.Blocks.Count);

        foreach (var block in layout.Blocks)
        {
            var kept = new List<OcrLine>(block.Lines.Count);

            foreach (var line in block.Lines)
            {
                if (IsLabel(line, layout, pictures))
                {
                    removed.Add(line);
                }
                else
                {
                    kept.Add(line);
                }
            }

            if (kept.Count > 0)
            {
                blocks.Add(kept.Count == block.Lines.Count ? block : block with { Lines = kept });
            }
        }

        return removed.Count == 0 ? (layout, []) : (layout with { Blocks = blocks }, removed);
    }

    /// <summary>Whether the line reads like running text rather than a label.</summary>
    public static bool IsRunningText(OcrLine line)
    {
        ArgumentNullException.ThrowIfNull(line);

        var words = line.Words.Count > 0
            ? line.Words.Count
            : line.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;

        return words >= RunningTextWords && (line.Confidence ?? 1) >= RunningTextConfidence;
    }

    private static bool IsLabel(OcrLine line, OcrResult layout, IReadOnlyList<PagePicture> pictures)
    {
        var x = (line.Bounds.Left + (line.Bounds.Width / 2.0)) / layout.ImageWidth;
        var y = (line.Bounds.Top + (line.Bounds.Height / 2.0)) / layout.ImageHeight;

        return pictures.Any(picture => picture.Region.Contains(x, y)) && !IsRunningText(line);
    }
}
