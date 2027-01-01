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
    /// A picture shown at this place: a page with the role <see cref="Models.PageRole.Illustration"/> – the
    /// paragraph's page is the illustration page – or a picture within a text page (<see cref="TextParagraph.PictureId"/>,
    /// #92). Its text is empty. Only the export places these in the reading flow – the composed book text
    /// (<see cref="BookText"/>) never holds one.
    /// </summary>
    Illustration = 2,
}
