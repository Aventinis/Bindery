namespace Bindery.Core.Text;

/// <summary>
/// Suggests chapter starts from the book text: headings such as "Chapter 3" or "Kapitel III", a heading that is
/// only a number, and a heading at the top of a page. The suggestion is strict: in doubt there is none.
/// </summary>
public interface IChapterSuggester
{
    /// <summary>
    /// Returns the suggested chapter starts in reading order. Headings that repeat the book's title are not
    /// suggested.
    /// </summary>
    IReadOnlyList<ChapterSuggestion> Suggest(BookText text, string bookTitle);
}
