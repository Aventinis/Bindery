using Bindery.Core.Models;
using Bindery.Core.Ocr;
using Bindery.Core.Text;
using Bindery.Text.ReadingOrder;

namespace Bindery.Text.PostProcessing;

/// <inheritdoc cref="IPageLineExtractor"/>
/// <remarks>
/// The rows of the reading order (<see cref="ArrangedPage"/>) become the lines; each region is a block. A
/// line's metrics refer to the edges of its block's column (<see cref="ColumnEdges"/>) – the edges of the whole
/// page for a block of fewer than <see cref="MinColumnRows"/> rows, such as a running header or a page number
/// on their own. Text is read as the user edits it (<see cref="EditableTextFormatter"/>): a blank line ends a
/// block, a line starting with "# " is a heading. With the page's layout its lines take the metrics of the
/// recognized lines they still match (<see cref="RecognizedLineMatch"/>). The labels within the page's pictures are
/// left out of a layout (<see cref="PictureLines"/>); a picture is placed before the first line below its top.
/// </remarks>
internal sealed class PageLineExtractor : IPageLineExtractor
{
    /// <summary>A block needs this many rows to measure its own column edges.</summary>
    private const int MinColumnRows = 3;

    public PageLines FromLayout(Guid pageId, OcrResult recognition, IReadOnlyList<PagePicture>? pictures = null)
    {
        ArgumentNullException.ThrowIfNull(recognition);

        var shown = PictureLines.Shown(pictures);
        var (layout, labels) = PictureLines.Remove(recognition, shown);
        var page = ArrangedPage.From(layout);
        var pageColumn = ColumnEdges.Of(page.Regions.SelectMany(rows => rows).ToList());
        var lines = new List<TextLine>();
        var middles = new List<double>();
        ArrangedRow? previous = null;

        for (var block = 0; block < page.Regions.Count; block++)
        {
            var rows = page.Regions[block];
            var column = rows.Count >= MinColumnRows ? ColumnEdges.Of(rows) : pageColumn;

            foreach (var row in rows)
            {
                lines.Add(new TextLine(row.Text, block, Measure(row, previous, column, page.LineHeight)));
                middles.Add(row.Bounds.MidY);
                previous = row;
            }
        }

        return new PageLines(pageId, lines)
        {
            Pictures = [.. shown.Select(picture => Place(picture, middles, recognition.ImageHeight))],
            RemovedLines = [.. labels.Select(label => new RemovedLine(pageId, label.Text, RemovedLineReason.Picture))],
        };
    }

    public PageLines FromText(
        Guid pageId,
        string text,
        OcrResult? recognition = null,
        IReadOnlyList<PagePicture>? pictures = null)
    {
        ArgumentNullException.ThrowIfNull(text);

        var lines = ReadText(text);

        if (recognition is not null)
        {
            var metrics = RecognizedLineMatch.Match(lines, FromLayout(pageId, recognition).Lines);
            lines = [.. lines.Select((line, index) => line with { Metrics = metrics[index] })];
        }

        return new PageLines(pageId, lines)
        {
            Pictures = [.. PictureLines.Shown(pictures).Select(picture => PlaceByHalf(picture, lines.Count))],
        };
    }

    /// <summary>A picture in a layout: before the first line whose middle lies below the picture's top.</summary>
    private static PageLinePicture Place(PagePicture picture, List<double> middles, int imageHeight)
    {
        var top = picture.Region.Top * imageHeight;
        var index = middles.FindIndex(middle => middle > top);

        return new PageLinePicture(picture.Id, index < 0 ? middles.Count : index);
    }

    /// <summary>A picture in text without positions: before the text if it sits in the upper half, else after it.</summary>
    private static PageLinePicture PlaceByHalf(PagePicture picture, int lineCount)
    {
        var middle = picture.Region.Top + (picture.Region.Height / 2);

        return new PageLinePicture(picture.Id, middle < 0.5 ? 0 : lineCount);
    }

    /// <summary>The lines of edited text without metrics.</summary>
    private static List<TextLine> ReadText(string text)
    {
        var lines = new List<TextLine>();
        var block = 0;
        var blankBefore = false;

        foreach (var line in text.ReplaceLineEndings("\n").Split('\n'))
        {
            var trimmed = line.Trim();

            if (trimmed.Length == 0)
            {
                blankBefore = true;
                continue;
            }

            if (blankBefore && lines.Count > 0)
            {
                block++;
            }

            blankBefore = false;
            lines.Add(ReadLine(trimmed, block));
        }

        return lines;
    }

    /// <summary>A line of edited text; a line starting with the heading marker is a heading.</summary>
    private static TextLine ReadLine(string text, int block)
    {
        if (text.StartsWith(EditableTextFormat.HeadingMarker, StringComparison.Ordinal))
        {
            var heading = text[EditableTextFormat.HeadingMarker.Length..].Trim();

            if (heading.Length > 0)
            {
                return new TextLine(heading, block, null, IsHeading: true, IsFromText: true);
            }
        }

        return new TextLine(text, block, null, IsFromText: true);
    }

    private static TextLineMetrics Measure(ArrangedRow row, ArrangedRow? previous, ColumnEdges column, double lineHeight)
    {
        var gapBefore = previous is null ? 0 : Math.Max(0, row.Bounds.Top - previous.Bounds.Bottom);
        var left = column.Left.At(row.Bounds.MidY);
        var right = column.Right.At(row.Bounds.MidY);
        var middle = (row.Bounds.Left + row.Bounds.Right) / 2.0;

        return new TextLineMetrics(
            Indent: (row.Bounds.Left - left) / lineHeight,
            RightGap: (right - row.Bounds.Right) / lineHeight,
            GapBefore: gapBefore / lineHeight,
            Height: row.WordHeight / lineHeight,
            CentreOffset: (middle - ((left + right) / 2)) / lineHeight);
    }
}
