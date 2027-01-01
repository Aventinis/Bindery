namespace Bindery.Core.Text;

/// <summary>
/// A paragraph of the book text: its lines joined, end-of-line hyphenation resolved.
/// </summary>
/// <param name="PageId">The page the paragraph starts on; it may continue on the following pages.</param>
/// <param name="Text">The paragraph's text on one line.</param>
/// <param name="Kind">Running text or a heading.</param>
/// <param name="StartsPage">
/// Whether the paragraph is the first on its page, at its top: no paragraph runs on into the page before it.
/// </param>
/// <param name="PictureId">
/// For an <see cref="TextParagraphKind.Illustration"/>, the picture within a text page it shows (#92);
/// <see langword="null"/> for a whole illustration page and for text.
/// </param>
public sealed record TextParagraph(
    Guid PageId,
    string Text,
    TextParagraphKind Kind,
    bool StartsPage = false,
    Guid? PictureId = null);
