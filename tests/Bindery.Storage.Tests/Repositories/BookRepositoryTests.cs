using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Storage.Tests.Infrastructure;

namespace Bindery.Storage.Tests.Repositories;

public sealed class BookRepositoryTests : IDisposable
{
    private readonly TestStorage _storage = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _storage.Dispose();

    [Fact]
    public async Task CreateAsync_StoresBookInScanningState()
    {
        var created = await _storage.Books.CreateAsync("The Hobbit", Ct);

        var stored = await _storage.Books.GetAsync(created.Id, Ct);

        Assert.Equal(created, stored);
        Assert.Equal(BookStatus.Scanning, created.Status);
        Assert.Equal(_storage.Clock.GetUtcNow(), created.CreatedAt);
        Assert.Null(created.Author);
        Assert.Null(created.CoverPageId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateAsync_RejectsBlankTitle(string title)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _storage.Books.CreateAsync(title, Ct));
    }

    [Fact]
    public async Task GetAsync_ReturnsNullForUnknownBook()
    {
        Assert.Null(await _storage.Books.GetAsync(Guid.NewGuid(), Ct));
    }

    [Fact]
    public async Task GetAllAsync_ReturnsMostRecentlyUpdatedFirst()
    {
        var first = await _storage.Books.CreateAsync("First", Ct);
        _storage.Clock.Advance(TimeSpan.FromMinutes(1));
        var second = await _storage.Books.CreateAsync("Second", Ct);
        _storage.Clock.Advance(TimeSpan.FromMinutes(1));
        await _storage.Books.UpdateAsync(first with { Author = "Someone" }, Ct);

        var books = await _storage.Books.GetAllAsync(Ct);

        Assert.Equal([first.Id, second.Id], books.Select(book => book.Id));
    }

    [Fact]
    public async Task UpdateAsync_SavesMetadataAndKeepsCreationTime()
    {
        var created = await _storage.Books.CreateAsync("Draft", Ct);
        _storage.Clock.Advance(TimeSpan.FromHours(1));
        var changes = created with
        {
            Title = "Der Hobbit",
            Author = "J. R. R. Tolkien",
            Language = "de",
            Status = BookStatus.Ready,
            CreatedAt = DateTimeOffset.UnixEpoch,
        };

        var updated = await _storage.Books.UpdateAsync(changes, Ct);
        var stored = await _storage.Books.GetAsync(created.Id, Ct);

        Assert.Equal(updated, stored);
        Assert.Equal("Der Hobbit", updated.Title);
        Assert.Equal("J. R. R. Tolkien", updated.Author);
        Assert.Equal("de", updated.Language);
        Assert.Equal(BookStatus.Ready, updated.Status);
        Assert.Equal(created.CreatedAt, updated.CreatedAt);
        Assert.Equal(_storage.Clock.GetUtcNow(), updated.UpdatedAt);
    }

    [Fact]
    public async Task UpdateAsync_ThrowsForUnknownBook()
    {
        var created = await _storage.Books.CreateAsync("Exists", Ct);

        await Assert.ThrowsAsync<EntityNotFoundException>(
            () => _storage.Books.UpdateAsync(created with { Id = Guid.NewGuid() }, Ct));
    }

    [Fact]
    public async Task UpdateAsync_AcceptsCoverPageOfSameBook()
    {
        var (book, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);

        var updated = await _storage.Books.UpdateAsync(book with { CoverPageId = left.Id }, Ct);

        Assert.Equal(left.Id, updated.CoverPageId);
    }

    [Fact]
    public async Task UpdateAsync_RejectsCoverPageOfOtherBook()
    {
        var (book, _, _, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct, "Book A");
        var (_, _, foreignPage, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct, "Book B");

        await Assert.ThrowsAsync<ArgumentException>(
            () => _storage.Books.UpdateAsync(book with { CoverPageId = foreignPage.Id }, Ct));
    }

    [Fact]
    public async Task DeleteAsync_RemovesBookWithAllDataAndFiles()
    {
        var (book, capture, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Texts.SaveAsync(left.Id, "Chapter one", PageTextSource.Ocr, 0.9, Ct);
        await _storage.Chapters.AddAsync(left.Id, 0, "One", cancellationToken: Ct);
        await _storage.Books.UpdateAsync(book with { CoverPageId = left.Id }, Ct);
        var bookDirectory = _storage.Files.GetBookDirectory(book.Id);

        var deleted = await _storage.Books.DeleteAsync(book.Id, Ct);

        Assert.True(deleted);
        Assert.Null(await _storage.Books.GetAsync(book.Id, Ct));
        Assert.Null(await _storage.Captures.GetAsync(capture.Id, Ct));
        Assert.Empty(await _storage.Pages.GetByBookAsync(book.Id, Ct));
        Assert.Null(await _storage.Texts.GetAsync(left.Id, Ct));
        Assert.Empty(await _storage.Chapters.GetByBookAsync(book.Id, Ct));
        Assert.False(Directory.Exists(bookDirectory));
    }

    [Fact]
    public async Task DeleteAsync_LeavesOtherBooksUntouched()
    {
        var (deletedBook, _, _, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct, "Deleted");
        var (keptBook, keptCapture, _, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct, "Kept");

        await _storage.Books.DeleteAsync(deletedBook.Id, Ct);

        Assert.NotNull(await _storage.Books.GetAsync(keptBook.Id, Ct));
        Assert.Equal(2, (await _storage.Pages.GetByBookAsync(keptBook.Id, Ct)).Count);
        Assert.NotNull(_storage.Files.FindFile(keptBook.Id, BookFileKind.Capture, keptCapture.Id));
    }

    [Fact]
    public async Task DeleteAsync_ReturnsFalseForUnknownBook()
    {
        Assert.False(await _storage.Books.DeleteAsync(Guid.NewGuid(), Ct));
    }
}
