using Bindery.Core.Ocr;

namespace Bindery.Core.Text;

/// <summary>
/// Reads the whole words of a page for the check for misread words: from its recognized layout, with the
/// recognition's confidence per word, or from its text.
/// </summary>
public interface IPageWordExtractor
{
    /// <summary>The words of a recognized page; the page is not checked.</summary>
    PageWords FromLayout(Guid pageId, OcrResult layout);

    /// <summary>
    /// The words of a page's text (lines as the page shows them, see <see cref="IEditableTextFormatter"/>), without
    /// confidences.
    /// </summary>
    /// <param name="pageId">The page.</param>
    /// <param name="text">The text.</param>
    /// <param name="isChecked">Whether the user wrote or checked the text.</param>
    PageWords FromText(Guid pageId, string text, bool isChecked);
}
