namespace Bindery.Core.Text;

/// <summary>
/// Checks chapter suggestions against the book's printed table of contents. An entry finds its page by the page
/// numbers printed in the book (removed from the book text as page furniture). A suggestion on that page whose
/// title matches is confirmed and takes the entry's title; without one, a paragraph of the page that matches
/// the title becomes a suggestion. If the contents clearly cover the book, suggestions between its chapters that
/// no entry confirms are dropped. In doubt nothing changes.
/// </summary>
public interface IContentsChapterMatcher
{
    /// <summary>
    /// Returns <paramref name="suggestions"/> checked against <paramref name="contents"/>, in reading order.
    /// </summary>
    /// <param name="text">The book text the suggestions were made from.</param>
    /// <param name="pageOrder">Every page of the book in reading order, also pages left out of the book text.</param>
    /// <param name="contents">The entries of all contents pages in reading order.</param>
    /// <param name="suggestions">The chapters suggested from the book text's headings.</param>
    IReadOnlyList<ChapterSuggestion> Match(
        BookText text,
        IReadOnlyList<Guid> pageOrder,
        IReadOnlyList<ContentsEntry> contents,
        IReadOnlyList<ChapterSuggestion> suggestions);
}
