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

    /// <summary>
    /// A page with the role <see cref="Models.PageRole.Illustration"/>, shown as a picture at this place; the
    /// paragraph's page is the illustration page and its text is empty. Only the export places these in the reading
    /// flow – the composed book text (<see cref="BookText"/>) never holds one.
    /// </summary>
    Illustration = 2,
}
