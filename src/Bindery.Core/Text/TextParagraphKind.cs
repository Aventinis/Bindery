namespace Bindery.Core.Text;

/// <summary>
/// What a paragraph of the book text is. Not persisted.
/// </summary>
public enum TextParagraphKind
{
    /// <summary>Running text.</summary>
    Paragraph = 0,

    /// <summary>
    /// A line set apart from the running text – larger or centred, such as a chapter title. A hint for the
    /// chapter structure (#11), not a decision.
    /// </summary>
    Heading = 1,
}
