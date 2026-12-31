using Bindery.Core.Ocr;

namespace Bindery.Core.Text;

/// <summary>
/// Turns a page into <see cref="PageLines"/>: from its recognized layout, with the position of every line,
/// or from text alone (a text the user edited), one line per line break.
/// </summary>
public interface IPageLineExtractor
{
    /// <summary>The lines of <paramref name="recognition"/> in reading order, with their metrics.</summary>
    PageLines FromLayout(Guid pageId, OcrResult recognition);

    /// <summary>
    /// The lines of <paramref name="text"/>: every line break ends a line, a blank line ends a block and a line
    /// starting with "# " is a heading (<see cref="IEditableTextFormatter"/>). With the page's
    /// <paramref name="recognition"/> a line that still matches a recognized line gets its metrics, so the
    /// page's edges keep what the photo shows (an indented first line, a short last line); other lines have none.
    /// </summary>
    PageLines FromText(Guid pageId, string text, OcrResult? recognition = null);
}
