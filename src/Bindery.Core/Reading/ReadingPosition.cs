namespace Bindery.Core.Reading;

/// <summary>
/// Where the reader stopped in a book. The position counts the paragraphs (headings included) of the whole e-book
/// text, so it stays valid when the font size changes or chapters are set differently.
/// </summary>
/// <param name="BookId">The book.</param>
/// <param name="Paragraph">Index of the first paragraph on the page, counted over the whole book from 0.</param>
/// <param name="Offset">Characters of that paragraph that lie on earlier pages.</param>
/// <param name="Progress">How far through the book text the page is, from 0 to 1.</param>
public sealed record ReadingPosition(Guid BookId, int Paragraph, int Offset, double Progress)
{
    /// <summary>The start of a book.</summary>
    public static ReadingPosition Start(Guid bookId)
    {
        return new ReadingPosition(bookId, 0, 0, 0);
    }
}
