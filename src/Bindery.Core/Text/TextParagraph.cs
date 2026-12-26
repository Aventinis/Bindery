namespace Bindery.Core.Text;

/// <summary>
/// A paragraph of the book text: its lines joined, end-of-line hyphenation resolved.
/// </summary>
/// <param name="PageId">The page the paragraph starts on; it may continue on the following pages.</param>
/// <param name="Text">The paragraph's text on one line.</param>
/// <param name="Kind">Running text or a heading.</param>
public sealed record TextParagraph(Guid PageId, string Text, TextParagraphKind Kind);
