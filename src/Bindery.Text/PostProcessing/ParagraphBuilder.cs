using Bindery.Core.Text;

namespace Bindery.Text.PostProcessing;

/// <summary>
/// Groups the lines of a page into paragraphs. A new paragraph starts with a new block, after a short line, at
/// an indented line and where a heading (<see cref="HeadingFinder"/>) begins or ends; consecutive heading lines
/// of a similar size form one heading. Indentation is measured against the lines just around a line, not the
/// whole page, so a margin that drifts on a curved page does not count as indentation.
/// For lines without positions (a text the user wrote) a line ends a paragraph if it is clearly shorter than
/// the page's typical line and ends like a sentence; a line the text marks as a heading is one.
/// </summary>
/// <remarks>
/// The flags at the page's edges decide whether a paragraph runs on to the next page (<see cref="PageBoundary"/>).
/// Lines read from text (<see cref="TextLine.IsFromText"/>) are grouped as if they had no positions: the metrics
/// they took from the recognized page only decide the edges – an indented first line starts a paragraph, a short
/// last line ends one –, so a paragraph the user joined or a heading marker the user removed stays as written.
/// </remarks>
internal static class ParagraphBuilder
{
    /// <summary>Indentation is compared with the lines up to this far above and below.</summary>
    private const int IndentNeighbourhood = 2;

    /// <summary>Heading lines whose heights differ by less than this belong to the same heading.</summary>
    private const double SameHeadingHeight = 0.3;

    /// <summary>Without positions a line ends a paragraph if it is at most this share of the typical length.</summary>
    private const double ShortTextLine = 0.7;

    /// <summary>Returns the paragraphs of a page that has at least one line.</summary>
    public static PageParagraphs Build(PageDraft page)
    {
        ArgumentNullException.ThrowIfNull(page);

        var lines = page.Lines;

        if (lines.Count == 0)
        {
            throw new ArgumentException("A page without lines has no paragraphs.", nameof(page));
        }

        var withinPage = lines.Select(WithinPage).ToList();
        var context = new PageContext(withinPage, HeadingFinder.Find(withinPage), TypicalLength(lines));
        var paragraphs = new List<DraftParagraph>();

        for (var index = 0; index < lines.Count; index++)
        {
            if (index == 0 || StartsParagraph(context, index))
            {
                var kind = context.Headings[index] ? TextParagraphKind.Heading : TextParagraphKind.Paragraph;
                paragraphs.Add(new DraftParagraph(page.PageId, [], kind));
            }

            paragraphs[^1].Lines.Add(lines[index].Text);
        }

        var starts = context.Headings[0] || IsIndented(context with { Lines = lines }, 0);
        var ends = context.Headings[^1] || EndsPage(lines[^1]);

        return new PageParagraphs(page.PageId, paragraphs, starts, ends);
    }

    /// <summary>The line as it counts within the page: a line read from text without the metrics it took over.</summary>
    private static TextLine WithinPage(TextLine line)
    {
        return line.IsFromText ? line with { Metrics = null } : line;
    }

    private static bool StartsParagraph(PageContext context, int index)
    {
        var line = context.Lines[index];
        var previous = context.Lines[index - 1];

        if (line.Block != previous.Block)
        {
            return true;
        }

        var isHeading = context.Headings[index];

        if (isHeading != context.Headings[index - 1])
        {
            return true;
        }

        if (isHeading)
        {
            return IsOtherHeading(line, previous);
        }

        return EndsParagraph(previous, context.TypicalLength) || IsIndented(context, index);
    }

    /// <summary>
    /// Whether a heading line starts a heading of its own after the heading line before it: it is set in another
    /// size. Marked headings without positions in one block are one heading.
    /// </summary>
    private static bool IsOtherHeading(TextLine line, TextLine previous)
    {
        if (line.Metrics is not { } metrics || previous.Metrics is not { } before)
        {
            return false;
        }

        return Math.Abs(metrics.Height - before.Height) >= SameHeadingHeight;
    }

    private static bool EndsParagraph(TextLine line, double typicalLength)
    {
        if (line.Metrics is { } metrics)
        {
            return LineShape.IsShort(metrics);
        }

        return line.Text.Length <= ShortTextLine * typicalLength && SentenceEnd.IsAtEnd(line.Text);
    }

    /// <summary>
    /// Whether the last line of a page ends its paragraph: a short line, or – without positions, where the next
    /// page's indentation is unknown – any line that ends like a sentence.
    /// </summary>
    private static bool EndsPage(TextLine line)
    {
        return line.Metrics is { } metrics ? LineShape.IsShort(metrics) : SentenceEnd.IsAtEnd(line.Text);
    }

    /// <summary>Whether the line starts right of the other body lines of its column around it (<see cref="InSameColumn"/>).</summary>
    private static bool IsIndented(PageContext context, int index)
    {
        var lines = context.Lines;
        var line = lines[index];

        if (line.Metrics is not { } metrics || context.Headings[index])
        {
            return false;
        }

        var from = Math.Max(0, index - IndentNeighbourhood);
        var to = Math.Min(lines.Count - 1, index + IndentNeighbourhood);
        var edge = double.MaxValue;

        for (var other = from; other <= to; other++)
        {
            var neighbour = lines[other];

            if (other != index && InSameColumn(lines, index, other) && neighbour.Metrics is { } around && !context.Headings[other])
            {
                edge = Math.Min(edge, around.Indent);
            }
        }

        var indent = metrics.Indent - edge;

        return edge < double.MaxValue && indent >= LineShape.MinIndent && indent <= LineShape.MaxIndent;
    }

    /// <summary>
    /// Whether two lines lie in the same column of text: in the same block or, for a line read from text – whose
    /// blocks are the paragraphs the user wrote, not the columns of the photo –, without a gap between them that
    /// sets text apart.
    /// </summary>
    private static bool InSameColumn(List<TextLine> lines, int index, int other)
    {
        if (lines[index].Block == lines[other].Block)
        {
            return true;
        }

        if (!lines[index].IsFromText)
        {
            return false;
        }

        for (var between = Math.Min(index, other) + 1; between <= Math.Max(index, other); between++)
        {
            if (lines[between].Metrics is not { } metrics || metrics.GapBefore >= LineShape.SeparatingGap)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>The median length of the page's lines, in characters.</summary>
    private static double TypicalLength(List<TextLine> lines)
    {
        var lengths = lines.Select(line => line.Text.Length).Order().ToList();

        return lengths[lengths.Count / 2];
    }

    /// <summary>A page's lines with what is known about them.</summary>
    private sealed record PageContext(List<TextLine> Lines, bool[] Headings, double TypicalLength);
}
