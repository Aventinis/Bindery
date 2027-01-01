using Bindery.Core.Models;

namespace Bindery.Core.Storage;

/// <summary>
/// Reads how far a book's content has changed and records the content an export was made from. The content version
/// rises by itself with every change that ends up in the e-book; no caller raises it.
/// </summary>
public interface IBookVersionRepository
{
    /// <summary>Returns the book's versions, or <see langword="null"/> if the book does not exist.</summary>
    Task<BookVersions?> GetAsync(Guid bookId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Records that the book's e-book was made from <paramref name="contentVersion"/> – the content version read before
    /// the export started, so changes made during the export leave the e-book outdated – with the rules
    /// <paramref name="rules"/>.
    /// </summary>
    /// <exception cref="EntityNotFoundException">The book does not exist.</exception>
    Task MarkExportedAsync(Guid bookId, long contentVersion, string rules, CancellationToken cancellationToken = default);
}
