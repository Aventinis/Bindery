using Bindery.Core.Export;
using Bindery.Core.Storage;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>"Exports" by writing a small file where the e-book belongs and counts the exports.</summary>
internal sealed class RecordingBookExportService(IBookFileStore files) : IBookExportService
{
    public int Exports { get; private set; }

    /// <summary>The state a stored e-book is reported in.</summary>
    public EbookState StoredState { get; set; } = EbookState.Current;

    public async Task<BookExport> ExportAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        Exports++;
        using var content = new MemoryStream([1, 2, 3]);
        var path = await files.WriteFileAsync(bookId, BookFileKind.Export, bookId, ".epub", content, cancellationToken);

        return new BookExport(path, "book.epub", 0, 0, false);
    }

    public Task<EbookState> GetStateAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        if (files.FindFile(bookId, BookFileKind.Export, bookId) is null)
        {
            return Task.FromResult(EbookState.None);
        }

        return Task.FromResult(StoredState);
    }
}
