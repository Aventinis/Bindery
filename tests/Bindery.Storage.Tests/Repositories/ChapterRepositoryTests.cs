using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Storage.Tests.Infrastructure;

namespace Bindery.Storage.Tests.Repositories;

public sealed class ChapterRepositoryTests : IDisposable
{
    private readonly TestStorage _storage = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _storage.Dispose();

    [Fact]
    public async Task AddAsync_ThenGetByBookAsync_ReturnsTheChapter()
    {
        var (book, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);

        var chapter = await _storage.Chapters.AddAsync(left.Id, "Chapter 1", Ct);

        Assert.Equal(book.Id, chapter.BookId);
        Assert.Equal([chapter], await _storage.Chapters.GetByBookAsync(book.Id, Ct));
    }

    [Fact]
    public async Task GetByBookAsync_OrdersByReadingOrderOfStartPages()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);
        var captures = await TestData.AppendCapturesAsync(_storage, book.Id, 2, Ct);
        var firstPages = await _storage.Pages.SetPagesForCaptureAsync(captures[0].Id, [PageSide.Left, PageSide.Right], Ct);
        var secondPages = await _storage.Pages.SetPagesForCaptureAsync(captures[1].Id, [PageSide.Single], Ct);
        var third = await _storage.Chapters.AddAsync(secondPages[0].Id, "Three", Ct);
        var second = await _storage.Chapters.AddAsync(firstPages[1].Id, "Two", Ct);
        var first = await _storage.Chapters.AddAsync(firstPages[0].Id, "One", Ct);

        Assert.Equal([first, second, third], await _storage.Chapters.GetByBookAsync(book.Id, Ct));

        await _storage.Captures.MoveAsync(captures[1].Id, 0, Ct);

        Assert.Equal([third, first, second], await _storage.Chapters.GetByBookAsync(book.Id, Ct));
    }

    [Fact]
    public async Task AddAsync_RejectsSecondChapterOnSamePage()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Chapters.AddAsync(left.Id, "First", Ct);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _storage.Chapters.AddAsync(left.Id, "Second", Ct));
    }

    [Fact]
    public async Task AddAsync_ThrowsForUnknownPage()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(() => _storage.Chapters.AddAsync(Guid.NewGuid(), "Title", Ct));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task AddAsync_RejectsBlankTitle(string title)
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);

        await Assert.ThrowsAsync<ArgumentException>(() => _storage.Chapters.AddAsync(left.Id, title, Ct));
    }

    [Fact]
    public async Task RenameAsync_ChangesTitle()
    {
        var (book, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        var chapter = await _storage.Chapters.AddAsync(left.Id, "Kapitel l", Ct);

        var renamed = await _storage.Chapters.RenameAsync(chapter.Id, "Kapitel 1", Ct);

        Assert.Equal(chapter with { Title = "Kapitel 1" }, renamed);
        Assert.Equal([renamed], await _storage.Chapters.GetByBookAsync(book.Id, Ct));
    }

    [Fact]
    public async Task RenameAsync_ThrowsForUnknownChapter()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(() => _storage.Chapters.RenameAsync(Guid.NewGuid(), "Title", Ct));
    }

    [Fact]
    public async Task DeleteAsync_RemovesChapter()
    {
        var (book, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        var chapter = await _storage.Chapters.AddAsync(left.Id, "One", Ct);

        Assert.True(await _storage.Chapters.DeleteAsync(chapter.Id, Ct));
        Assert.False(await _storage.Chapters.DeleteAsync(chapter.Id, Ct));
        Assert.Empty(await _storage.Chapters.GetByBookAsync(book.Id, Ct));
    }

    [Fact]
    public async Task Chapter_IsDeletedWithItsStartPage()
    {
        var (book, capture, _, right) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Chapters.AddAsync(right.Id, "Starts on the right page", Ct);

        await _storage.Pages.SetPagesForCaptureAsync(capture.Id, [PageSide.Left], Ct);

        Assert.Empty(await _storage.Chapters.GetByBookAsync(book.Id, Ct));
    }
}
