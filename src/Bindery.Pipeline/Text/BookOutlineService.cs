using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Core.Text;

namespace Bindery.Pipeline.Text;

/// <inheritdoc cref="IBookOutlineService"/>
/// <remarks>
/// Chapters are suggested from the book text's headings and checked against the printed table of contents: the
/// entries of the pages with the role <see cref="PageRole.Contents"/>, read from their stored layouts one page at
/// a time (<see cref="IContentsChapterMatcher"/>).
/// </remarks>
internal sealed class BookOutlineService(
    IBookRepository books,
    IPageRepository pages,
    IChapterRepository chapters,
    IBookTextService texts,
    IChapterSuggester suggester,
    IPageLayoutRepository layouts,
    IContentsReader contentsReader,
    IContentsChapterMatcher contentsMatcher) : IBookOutlineService
{
    public async Task<BookOutline> LoadAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        var book = await books.GetAsync(bookId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Book), bookId);
        var text = await texts.ComposeAsync(bookId, cancellationToken);
        var bookPages = await pages.GetByBookAsync(bookId, cancellationToken);
        var pageOrder = bookPages.Select(page => page.Id).ToList();
        var contents = await ContentsAsync(bookPages, cancellationToken);
        var suggestions = contentsMatcher.Match(text, pageOrder, contents, suggester.Suggest(text, book.Title));

        await chapters.ReplaceSuggestionsAsync(bookId, suggestions, cancellationToken);

        var bookChapters = await chapters.GetByBookAsync(bookId, cancellationToken);

        return new BookOutline(text, pageOrder, bookChapters);
    }

    /// <summary>The entries of the book's contents pages in reading order.</summary>
    private async Task<List<ContentsEntry>> ContentsAsync(IReadOnlyList<Page> bookPages, CancellationToken cancellationToken)
    {
        var entries = new List<ContentsEntry>();

        foreach (var page in bookPages.Where(page => page.Role == PageRole.Contents))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (await layouts.GetAsync(page.Id, cancellationToken) is { } layout)
            {
                entries.AddRange(contentsReader.Read(layout));
            }
        }

        return entries;
    }
}
