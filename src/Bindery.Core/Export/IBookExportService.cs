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
}
