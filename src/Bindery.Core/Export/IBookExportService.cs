namespace Bindery.Core.Export;

/// <summary>
/// Makes the e-book of a stored book: its text (book text pages only, divided into chapters), its metadata and
/// its cover page rendered in colour. A new export replaces the previous one of the book.
/// </summary>
public interface IBookExportService
{
    /// <summary>Exports the book and returns the stored e-book.</summary>
    /// <exception cref="Storage.EntityNotFoundException">The book does not exist.</exception>
    Task<BookExport> ExportAsync(Guid bookId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether the book has a stored e-book and whether it was made from the book as it is now. The one rule the
    /// library, the reader and the export screen go by.
    /// </summary>
    Task<EbookState> GetStateAsync(Guid bookId, CancellationToken cancellationToken = default);
}
