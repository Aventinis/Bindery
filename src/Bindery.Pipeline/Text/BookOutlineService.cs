using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Core.Text;

namespace Bindery.Pipeline.Text;

/// <inheritdoc cref="IBookOutlineService"/>
internal sealed class BookOutlineService(
    IBookRepository books,
    IPageRepository pages,
    IChapterRepository chapters,
    IBookTextService texts,
    IChapterSuggester suggester) : IBookOutlineService
{
    public async Task<BookOutline> LoadAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        var book = await books.GetAsync(bookId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Book), bookId);
        var text = await texts.ComposeAsync(bookId, cancellationToken);
        var suggestions = suggester.Suggest(text, book.Title);

        await chapters.ReplaceSuggestionsAsync(bookId, suggestions, cancellationToken);

        var bookPages = await pages.GetByBookAsync(bookId, cancellationToken);
        var bookChapters = await chapters.GetByBookAsync(bookId, cancellationToken);

        return new BookOutline(text, [.. bookPages.Select(page => page.Id)], bookChapters);
    }
}
