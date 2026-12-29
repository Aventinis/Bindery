using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Core.Text;

namespace Bindery.Pipeline.Text;

/// <inheritdoc cref="IBookContentService"/>
/// <remarks>Without a chosen cover the first page of the book – the first capture – is the cover.</remarks>
internal sealed class BookContentService(
    IBookRepository books,
    IBookOutlineService outlines,
    IChapterDivider divider) : IBookContentService
{
    public async Task<BookContent> ComposeAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        var book = await books.GetAsync(bookId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Book), bookId);
        var outline = await outlines.LoadAsync(bookId, cancellationToken);
        var sections = divider.Divide(outline.Text, outline.PageOrder, outline.Chapters);
        Guid? firstPage = outline.PageOrder.Count > 0 ? outline.PageOrder[0] : null;

        return new BookContent(book, book.CoverPageId ?? firstPage, sections);
    }
}
