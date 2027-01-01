using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Core.Text;

namespace Bindery.Pipeline.Text;

/// <inheritdoc cref="IBookTextService"/>
/// <remarks>
/// A page's lines come from the text the user edited – with the positions of the lines the stored layout still
/// holds, so the page's edges keep their paragraph cues –, else from the stored layout – with positions, for the
/// best paragraphs – and, for a page recognized before layouts were stored, from its text. Each layout is
/// loaded, turned into lines and dropped before the next page, so the book never holds more than one layout. The
/// pictures within text pages (#92) go along with each page's lines, which leave out the labels within them.
/// </remarks>
internal sealed class BookTextService(
    IPageRepository pages,
    IPageTextRepository texts,
    IPageLayoutRepository layouts,
    IPagePictureRepository pictures,
    IPageLineExtractor extractor,
    IBookTextComposer composer) : IBookTextService
{
    public async Task<BookText> ComposeAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        var bookPages = await pages.GetByBookAsync(bookId, cancellationToken);
        var bookPictures = await pictures.GetForBookAsync(bookId, cancellationToken);
        var picturesByPage = bookPictures.ToLookup(picture => picture.PageId);
        var lines = new List<PageLines>();

        foreach (var page in bookPages.Where(page => page.Role.IsBookText()))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (await LinesOfAsync(page.Id, [.. picturesByPage[page.Id]], cancellationToken) is { } pageLines)
            {
                lines.Add(pageLines);
            }
        }

        return composer.Compose(lines);
    }

    /// <summary>The lines of a page, or <see langword="null"/> if it has no text yet.</summary>
    private async Task<PageLines?> LinesOfAsync(
        Guid pageId,
        IReadOnlyList<PagePicture> pagePictures,
        CancellationToken cancellationToken)
    {
        var text = await texts.GetAsync(pageId, cancellationToken);
        var layout = await layouts.GetAsync(pageId, cancellationToken);

        if (text?.Source == PageTextSource.UserEdited)
        {
            return extractor.FromText(pageId, text.Text, layout, pagePictures) with { IsChecked = true };
        }

        if (layout is not null)
        {
            return extractor.FromLayout(pageId, layout, pagePictures);
        }

        return text is null ? null : extractor.FromText(pageId, text.Text);
    }
}
