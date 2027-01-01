using Bindery.Core.Export;
using Bindery.Core.Models;
using Bindery.Core.Processing;
using Bindery.Core.Reading;
using Bindery.Core.Storage;
using Bindery.Pipeline.Library;
using Bindery.Pipeline.Tests.Infrastructure;

namespace Bindery.Pipeline.Tests.Library;

public sealed class LibraryServiceTests : IDisposable
{
    private readonly DirectoryBookFileStore _files = new();
    private readonly InMemoryBookRepository _books = new();
    private readonly InMemoryCaptureRepository _captures;
    private readonly FixedBookProcessingService _processing = new();
    private readonly RecordingCoverThumbnails _covers = new();
    private readonly InMemoryReadingPositionRepository _positions = new();
    private readonly RecordingBookExportService _exports;
    private readonly LibraryService _service;

    public LibraryServiceTests()
    {
        _captures = new InMemoryCaptureRepository(_files);
        _exports = new RecordingBookExportService(_files);
        _service = new LibraryService(_books, _captures, _processing, _exports, _covers, _positions);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _files.Dispose();
    }

    [Fact]
    public async Task GetBooksAsync_ListsTheBooksInTheRepositorysOrder()
    {
        var first = _books.Add(Guid.CreateVersion7(), "First");
        var second = _books.Add(Guid.CreateVersion7(), "Second");

        var books = await _service.GetBooksAsync(Ct);

        Assert.Equal([first.Id, second.Id], books.Select(entry => entry.Book.Id));
    }

    [Fact]
    public async Task GetBooksAsync_CountsPhotosAndReportsProgress()
    {
        var book = _books.Add(Guid.CreateVersion7());
        await AddCaptureAsync(book.Id);
        await AddCaptureAsync(book.Id);
        var progress = new BookProcessingProgress(4, 3, 1);
        _processing.Set(book.Id, progress);

        var entry = Assert.Single(await _service.GetBooksAsync(Ct));

        Assert.Equal(2, entry.CaptureCount);
        Assert.Equal(progress, entry.Progress);
        Assert.False(entry.HasExport);
    }

    [Fact]
    public async Task GetBooksAsync_ReportsAnExportedBook()
    {
        var book = _books.Add(Guid.CreateVersion7());
        using var content = new MemoryStream([1]);
        await _files.WriteFileAsync(book.Id, BookFileKind.Export, book.Id, ".epub", content, Ct);

        var entry = Assert.Single(await _service.GetBooksAsync(Ct));

        Assert.True(entry.HasExport);
        Assert.Equal(EbookState.Current, entry.Ebook);
    }

    [Fact]
    public async Task GetBooksAsync_ReportsAnOutdatedEbook()
    {
        var book = _books.Add(Guid.CreateVersion7());
        await _exports.ExportAsync(book.Id, Ct);
        _exports.StoredState = EbookState.Outdated;

        var entry = Assert.Single(await _service.GetBooksAsync(Ct));

        Assert.True(entry.HasExport);
        Assert.Equal(EbookState.Outdated, entry.Ebook);
    }

    [Fact]
    public async Task GetBooksAsync_ReportsHowFarABookWasRead()
    {
        var read = _books.Add(Guid.CreateVersion7());
        var unread = _books.Add(Guid.CreateVersion7());
        await _positions.SetAsync(new ReadingPosition(read.Id, 40, 3, 0.35), Ct);

        var books = await _service.GetBooksAsync(Ct);

        Assert.Equal(0.35, books.Single(entry => entry.Book.Id == read.Id).ReadingProgress);
        Assert.Null(books.Single(entry => entry.Book.Id == unread.Id).ReadingProgress);
    }

    [Fact]
    public async Task GetBooksAsync_ReturnsNothingForAnEmptyLibrary()
    {
        Assert.Empty(await _service.GetBooksAsync(Ct));
    }

    [Fact]
    public async Task RenameAsync_StoresTheTrimmedTitle()
    {
        var book = _books.Add(Guid.CreateVersion7(), "Old");

        var renamed = await _service.RenameAsync(book.Id, "  New title ", Ct);

        Assert.Equal("New title", renamed.Title);
        Assert.Equal("New title", (await _books.GetAsync(book.Id, Ct))!.Title);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task RenameAsync_RejectsAnEmptyTitle(string title)
    {
        var book = _books.Add(Guid.CreateVersion7(), "Old");

        await Assert.ThrowsAsync<ArgumentException>(() => _service.RenameAsync(book.Id, title, Ct));
        Assert.Equal("Old", (await _books.GetAsync(book.Id, Ct))!.Title);
    }

    [Fact]
    public async Task RenameAsync_FailsForAnUnknownBook()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(() => _service.RenameAsync(Guid.CreateVersion7(), "Title", Ct));
    }

    [Fact]
    public async Task DeleteAsync_DeletesTheBookAndItsCoverPreviews()
    {
        var book = _books.Add(Guid.CreateVersion7());

        Assert.True(await _service.DeleteAsync(book.Id, Ct));

        Assert.Null(await _books.GetAsync(book.Id, Ct));
        Assert.Equal([book.Id], _covers.Removed);
    }

    [Fact]
    public async Task DeleteAsync_ReportsAnUnknownBook()
    {
        Assert.False(await _service.DeleteAsync(Guid.CreateVersion7(), Ct));
    }

    private async Task<ScanCapture> AddCaptureAsync(Guid bookId)
    {
        using var image = new MemoryStream([1, 2, 3]);

        return await _captures.AppendAsync(bookId, CaptureMode.DoublePage, image, Ct);
    }
}
