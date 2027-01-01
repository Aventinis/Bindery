using Bindery.Core.Export;
using Bindery.Core.Models;
using Bindery.Core.Reading;
using Bindery.Core.Storage;

namespace Bindery.Pipeline.Reading;

/// <inheritdoc cref="IReaderService"/>
internal sealed class ReaderService(
    IBookRepository books,
    IBookFileStore files,
    IBookExportService exports,
    IEpubReader epubs,
    IReadingPositionRepository positions) : IReaderService
{
    private const string Extension = ".epub";

    public async Task<ReaderBook> OpenAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        await EnsureBookExistsAsync(bookId, cancellationToken);

        var filePath = files.FindFile(bookId, BookFileKind.Export, bookId)
            ?? (await exports.ExportAsync(bookId, cancellationToken)).FilePath;

        return await LoadAsync(bookId, filePath, cancellationToken);
    }

    public async Task<ReaderBook> RecreateAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        await EnsureBookExistsAsync(bookId, cancellationToken);

        var export = await exports.ExportAsync(bookId, cancellationToken);

        return await LoadAsync(bookId, export.FilePath, cancellationToken);
    }

    public Task SavePositionAsync(ReadingPosition position, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(position);

        return positions.SetAsync(position, cancellationToken);
    }

    private async Task<ReaderBook> LoadAsync(Guid bookId, string filePath, CancellationToken cancellationToken)
    {
        if (!filePath.EndsWith(Extension, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException($"'{filePath}' is not an e-book file.");
        }

        var outline = await epubs.ReadOutlineAsync(filePath, cancellationToken);
        var stored = await positions.GetAsync(bookId, cancellationToken) ?? ReadingPosition.Start(bookId);
        var state = await exports.GetStateAsync(bookId, cancellationToken);

        return new ReaderBook(bookId, filePath, outline, WithinBook(stored, outline), state == EbookState.Outdated);
    }

    /// <summary>A position past the end of a book that became shorter moves to its last paragraph.</summary>
    private static ReadingPosition WithinBook(ReadingPosition position, EpubOutline outline)
    {
        if (position.Paragraph < outline.ParagraphCount)
        {
            return position;
        }

        return position with { Paragraph = Math.Max(0, outline.ParagraphCount - 1), Offset = 0 };
    }

    private async Task EnsureBookExistsAsync(Guid bookId, CancellationToken cancellationToken)
    {
        _ = await books.GetAsync(bookId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Book), bookId);
    }
}
