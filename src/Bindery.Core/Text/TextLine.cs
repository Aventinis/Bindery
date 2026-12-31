namespace Bindery.Core.Text;

/// <summary>
/// A line of a page in reading order.
/// </summary>
/// <param name="Text">The line's text.</param>
/// <param name="Block">
/// The block of text the line belongs to, counted from 0 in reading order: a block ends at a wide gap, at a
/// column or, in text the user wrote, at a blank line. A new block always starts a new paragraph.
/// </param>
/// <param name="Metrics">
/// Where the line sits on the page, or <see langword="null"/> if only its text is known. A line read from text
/// gets the metrics of the recognized line it still matches (<paramref name="IsFromText"/>).
/// </param>
/// <param name="IsHeading">
/// Whether the text marks the line as a heading (in text the user edited, a line starting with "# "). Lines from
/// a layout are never marked: their headings are found from their positions.
/// </param>
/// <param name="IsFromText">
/// Whether the line was read from text (a text the user edited) rather than from a layout. Its metrics, if any,
/// only describe the page's edges – whether the page starts or ends a paragraph, whether a line is set apart like
/// a running header –, while the paragraphs and headings within the page follow the text.
/// </param>
public sealed record TextLine(string Text, int Block, TextLineMetrics? Metrics, bool IsHeading = false, bool IsFromText = false);
