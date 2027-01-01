namespace Bindery.Core.Text;

/// <summary>
/// Sets the e-book's text typographically: the straight quotation marks and apostrophes the recognition returns
/// (<c>'</c>, <c>"</c>) become those of the book's convention (<c>‘…’</c>, <c>“…”</c>, <c>„…“</c>, <c>don’t</c>),
/// hyphens between spaces become dashes (<c>–</c>) and three dots an ellipsis (<c>…</c>).
/// </summary>
public interface ITypesetter
{
    /// <summary>
    /// Returns <paramref name="sections"/> with typographic marks in their titles, headings and paragraphs. Each
    /// quotation mark, apostrophe and dash is replaced by exactly one character; each ellipsis shortens the text by
    /// two. A mark whose role is unclear stays as it is.
    /// </summary>
    /// <param name="sections">The sections of the book.</param>
    /// <param name="language">The book's language tag (<c>en</c>, <c>de-AT</c>), or <see langword="null"/>.</param>
    IReadOnlyList<ChapterText> Typeset(IReadOnlyList<ChapterText> sections, string? language);
}
