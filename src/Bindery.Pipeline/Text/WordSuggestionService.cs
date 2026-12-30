using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Core.Text;

namespace Bindery.Pipeline.Text;

/// <inheritdoc cref="IWordSuggestionService"/>
/// <remarks>
/// The words of a page come from the text the user edited, else from the stored layout – with the confidence of
/// each word – and, for a page recognized before layouts were stored, from its text. One layout is loaded at a
/// time and only its words are kept.
/// </remarks>
internal sealed class WordSuggestionService(
    IPageRepository pages,
    IPageTextRepository texts,
    IPageLayoutRepository layouts,
    IWordDismissalRepository dismissals,
    IPageWordExtractor extractor,
    IWordSuggester suggester) : IWordSuggestionService
{
    public async Task<IReadOnlyList<PageWordSuggestions>> SuggestAsync(
        Guid bookId,
        CancellationToken cancellationToken = default)
    {
        var bookPages = await pages.GetByBookAsync(bookId, cancellationToken);
        var words = new List<PageWords>();

        foreach (var page in bookPages.Where(page => page.Role.IsBookText()))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (await WordsOfAsync(page.Id, cancellationToken) is { } pageWords)
            {
                words.Add(pageWords);
            }
        }

        var dismissed = await dismissals.GetByBookAsync(bookId, cancellationToken);

        return suggester.Suggest(words, dismissed);
    }

    public Task DismissAsync(Guid bookId, string word, CancellationToken cancellationToken = default)
    {
        return dismissals.AddAsync(bookId, word, cancellationToken);
    }

    /// <summary>The words of a page, or <see langword="null"/> if it has no text yet.</summary>
    private async Task<PageWords?> WordsOfAsync(Guid pageId, CancellationToken cancellationToken)
    {
        var text = await texts.GetAsync(pageId, cancellationToken);

        if (text?.Source == PageTextSource.UserEdited)
        {
            return extractor.FromText(pageId, text.Text, isChecked: true);
        }

        var layout = await layouts.GetAsync(pageId, cancellationToken);

        if (layout is not null)
        {
            return extractor.FromLayout(pageId, layout);
        }

        return text is null ? null : extractor.FromText(pageId, text.Text, isChecked: false);
    }
}
