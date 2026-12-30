namespace Bindery.Core.Text;

/// <summary>
/// Suggests corrections for probably misread words of a stored book (<see cref="IWordSuggester"/>) and remembers
/// the words the user keeps. Suggestions are computed on demand, never stored.
/// </summary>
public interface IWordSuggestionService
{
    /// <summary>
    /// The suggestions for the pages of the book text: recognized pages from their stored layouts, pages the user
    /// edited only count as the book's spelling.
    /// </summary>
    Task<IReadOnlyList<PageWordSuggestions>> SuggestAsync(Guid bookId, CancellationToken cancellationToken = default);

    /// <summary>Keeps <paramref name="word"/> as it is: no page of the book gets a suggestion for it again.</summary>
    /// <exception cref="Storage.EntityNotFoundException">The book does not exist.</exception>
    Task DismissAsync(Guid bookId, string word, CancellationToken cancellationToken = default);
}
