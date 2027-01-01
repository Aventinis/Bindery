using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Core.Text;
using Bindery.Pipeline.Pictures;

namespace Bindery.Pipeline.Text;

/// <inheritdoc cref="IBookContentService"/>
/// <remarks>
/// Without a chosen cover the first page of the book – the first capture – is the cover. The pictures within text
/// pages (<see cref="PicturePlacement"/>, #92) and the illustration pages (<see cref="IllustrationPlacement"/>) are
/// placed in the text after the chapters were suggested and before it is divided, so each picture lands in the chapter
/// the reader meets it in. A picture across a double page is placed once, at its left page (<see cref="SpreadVisibility"/>,
/// #102, #103). Straight quotation marks, dashes and ellipses become typographic ones in the book's convention (<see cref="ITypesetter"/>, #88, #97) – only here, for the e-book: the
/// page texts and the book text the chapters are suggested from keep what the recognition returned.
/// </remarks>
internal sealed class BookContentService(
    IBookRepository books,
    IPageRepository pages,
    IBookOutlineService outlines,
    IChapterDivider divider,
    ITypesetter typesetter,
    IPictureSpreadFinder spreads) : IBookContentService
{
    public async Task<BookContent> ComposeAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        var book = await books.GetAsync(bookId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Book), bookId);
        var outline = await outlines.LoadAsync(bookId, cancellationToken);
        var illustrations = await IllustrationPagesAsync(bookId, cancellationToken);
        var bookSpreads = await spreads.FindAsync(bookId, cancellationToken);
        var leftOut = SpreadVisibility.Decide(bookSpreads, outline.Text, outline.PageOrder, illustrations);
        var pictures = PicturePlacement.Insert(outline.Text, leftOut.Pictures);
        illustrations.ExceptWith(leftOut.Pages);
        var text = IllustrationPlacement.Insert(pictures, outline.PageOrder, illustrations);
        var sections = typesetter.Typeset(divider.Divide(text, outline.PageOrder, outline.Chapters), book.Language);
        Guid? firstPage = outline.PageOrder.Count > 0 ? outline.PageOrder[0] : null;

        return new BookContent(book, book.CoverPageId ?? firstPage, sections);
    }

    private async Task<HashSet<Guid>> IllustrationPagesAsync(Guid bookId, CancellationToken cancellationToken)
    {
        var bookPages = await pages.GetByBookAsync(bookId, cancellationToken);

        return bookPages
            .Where(page => page.Role == PageRole.Illustration)
            .Select(page => page.Id)
            .ToHashSet();
    }
}
