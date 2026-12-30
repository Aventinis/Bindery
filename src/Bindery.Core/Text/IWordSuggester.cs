namespace Bindery.Core.Text;

/// <summary>
/// Finds words that were probably misread and suggests the word they most likely are – from the book's own
/// spelling, without a dictionary: a word that is rare in the book, recognized with low confidence, and that turns
/// into a frequent word of the book by one typical misreading (a missing umlaut, "B" for "ß", "rn" for "m", …).
/// In doubt a word gets no suggestion; nothing is ever replaced without the user.
/// </summary>
public interface IWordSuggester
{
    /// <summary>
    /// Suggests corrections for the pages of one book, given in reading order.
    /// </summary>
    /// <param name="pages">Every page of the book text; checked pages only count their words.</param>
    /// <param name="dismissedWords">Words the user kept as they are in this book (case is ignored).</param>
    /// <returns>The pages with at least one suggestion, in the order given.</returns>
    IReadOnlyList<PageWordSuggestions> Suggest(IReadOnlyList<PageWords> pages, IReadOnlyCollection<string> dismissedWords);
}
