using Bindery.Core.Export;
using Bindery.Core.Library;
using Bindery.Core.Models;
using Bindery.Core.Processing;
using Bindery.Core.Reading;
using Bindery.Core.Storage;

namespace Bindery.Pipeline.Library;

/// <inheritdoc cref="ILibraryService"/>
internal sealed class LibraryService(
    IBookRepository books,
    ICaptureRepository captures,
    IBookProcessingService processing,
    IBookExportService exports,
    IBookCoverThumbnails covers,
    IReadingPositionRepository positions) : ILibraryService
{
    public async Task<IReadOnlyList<LibraryBook>> GetBooksAsync(CancellationToken cancellationToken = default)
    {
        var stored = await books.GetAllAsync(cancellationToken);
        var result = new List<LibraryBook>(stored.Count);

        foreach (var book in stored)
        {
            result.Add(await DescribeAsync(book, cancellationToken));
        }

        return result;
    }

    public async Task<Book> RenameAsync(Guid bookId, string title, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        var book = await books.GetAsync(bookId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Book), bookId);

        return await books.UpdateAsync(book with { Title = title.Trim() }, cancellationToken);
    }

    public async Task<bool> DeleteAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        // Rows and files first; the previews only live in the cache.
        var deleted = await books.DeleteAsync(bookId, cancellationToken);
        covers.Remove(bookId);

        return deleted;
    }

    private async Task<LibraryBook> DescribeAsync(Book book, CancellationToken cancellationToken)
    {
        var bookCaptures = await captures.GetByBookAsync(book.Id, cancellationToken);
        var progress = await processing.GetProgressAsync(book.Id, cancellationToken);
        var ebook = await exports.GetStateAsync(book.Id, cancellationToken);
        var position = await positions.GetAsync(book.Id, cancellationToken);

        return new LibraryBook(
            book,
            bookCaptures.Count,
            progress,
            ebook != EbookState.None,
            position?.Progress,
            ebook == EbookState.Outdated);
    }
}
