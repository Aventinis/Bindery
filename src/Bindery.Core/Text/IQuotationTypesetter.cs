namespace Bindery.Core.Text;

/// <summary>
/// Turns the straight quotation marks and apostrophes the recognition returns (<c>'</c>, <c>"</c>) into the
/// typographic ones of the book's convention (<c>‘…’</c>, <c>“…”</c>, <c>„…“</c>, <c>don’t</c>), for the e-book.
/// </summary>
public interface IQuotationTypesetter
{
    /// <summary>
    /// Returns <paramref name="sections"/> with typographic marks in their titles, headings and paragraphs. Each mark
    /// is replaced by exactly one character, so every text keeps its length; a mark whose role is unclear stays
    /// straight.
    /// </summary>
    /// <param name="sections">The sections of the book.</param>
    /// <param name="language">The book's language tag (<c>en</c>, <c>de-AT</c>), or <see langword="null"/>.</param>
    IReadOnlyList<ChapterText> Typeset(IReadOnlyList<ChapterText> sections, string? language);
}
