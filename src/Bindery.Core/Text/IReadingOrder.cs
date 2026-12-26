using Bindery.Core.Ocr;

namespace Bindery.Core.Text;

/// <summary>
/// Puts the recognized lines of a page into reading order from their positions, independent of the order in
/// which the engine reports its blocks: pieces of one line are joined, columns are read one after the other.
/// </summary>
public interface IReadingOrder
{
    /// <summary>
    /// Returns the text of <paramref name="recognition"/> in reading order: lines separated by a line break,
    /// separate blocks of text (heading, columns, page number) by a blank line.
    /// </summary>
    string Arrange(OcrResult recognition);
}
