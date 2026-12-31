using Bindery.Core.Ocr;

namespace Bindery.Core.Text;

/// <summary>
/// Reads the entries of a printed table of contents from a page's recognized layout: lines that end in an arabic
/// page number set apart from their title. Lines without such a number – the heading, a part title, the first
/// line of a title that wraps – are not entries.
/// </summary>
public interface IContentsReader
{
    /// <summary>Returns the entries of <paramref name="recognition"/> from top to bottom; none for another page.</summary>
    IReadOnlyList<ContentsEntry> Read(OcrResult recognition);
}
