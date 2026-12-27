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
/// block, a line starting with "# " is a heading.
/// </remarks>
internal sealed class PageLineExtractor : IPageLineExtractor
{
    /// <summary>A block needs this many rows to measure its own column edges.</summary>
    private const int MinColumnRows = 3;

    public PageLines FromLayout(Guid pageId, OcrResult recognition)
    {
        ArgumentNullException.ThrowIfNull(recognition);

        var page = ArrangedPage.From(recognition);
        var pageColumn = ColumnEdges.Of(page.Regions.SelectMany(rows => rows).ToList());
        var lines = new List<TextLine>();
        ArrangedRow? previous = null;

        for (var block = 0; block < page.Regions.Count; block++)
        {
            var rows = page.Regions[block];
            var column = rows.Count >= MinColumnRows ? ColumnEdges.Of(rows) : pageColumn;

            foreach (var row in rows)
            {
                lines.Add(new TextLine(row.Text, block, Measure(row, previous, column, page.LineHeight)));
                previous = row;
            }
        }

        return new PageLines(pageId, lines);
    }

    public PageLines FromText(Guid pageId, string text)
    {
        ArgumentNullException.ThrowIfNull(text);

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

        return new PageLines(pageId, lines);
    }

    /// <summary>A line of edited text; a line starting with the heading marker is a heading.</summary>
    private static TextLine ReadLine(string text, int block)
    {
        if (text.StartsWith(EditableTextFormat.HeadingMarker, StringComparison.Ordinal))
        {
            var heading = text[EditableTextFormat.HeadingMarker.Length..].Trim();

            if (heading.Length > 0)
            {
                return new TextLine(heading, block, null, IsHeading: true);
            }
        }

        return new TextLine(text, block, null);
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
