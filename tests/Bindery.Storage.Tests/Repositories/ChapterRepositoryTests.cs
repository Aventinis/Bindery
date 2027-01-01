using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Storage.Tests.Infrastructure;
using Microsoft.Data.Sqlite;

namespace Bindery.Storage.Tests.Repositories;

public sealed class ChapterRepositoryTests : IDisposable
{
    private readonly TestStorage _storage = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _storage.Dispose();

    [Fact]
    public async Task AddAsync_ThenGetByBookAsync_ReturnsTheUsersChapter()
    {
        var (book, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);

        var chapter = await _storage.Chapters.AddAsync(left.Id, 1, "Chapter 1", cancellationToken: Ct);

        Assert.Equal(new Chapter(chapter.Id, book.Id, "Chapter 1", left.Id, 1, ChapterSource.User), chapter);
        Assert.Equal([chapter], await _storage.Chapters.GetByBookAsync(book.Id, Ct));
    }

    [Fact]
    public async Task GetByBookAsync_OrdersByReadingOrderOfStartPagesThenParagraph()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);
        var captures = await TestData.AppendCapturesAsync(_storage, book.Id, 2, Ct);
        var firstPages = await _storage.Pages.SetPagesForCaptureAsync(captures[0].Id, [PageSide.Left, PageSide.Right], Ct);
        var secondPages = await _storage.Pages.SetPagesForCaptureAsync(captures[1].Id, [PageSide.Single], Ct);
        var fourth = await _storage.Chapters.AddAsync(secondPages[0].Id, 0, "Four", cancellationToken: Ct);
        var third = await _storage.Chapters.AddAsync(firstPages[1].Id, 3, "Three", cancellationToken: Ct);
        var second = await _storage.Chapters.AddAsync(firstPages[1].Id, 0, "Two", cancellationToken: Ct);
        var first = await _storage.Chapters.AddAsync(firstPages[0].Id, 0, "One", cancellationToken: Ct);

        Assert.Equal([first, second, third, fourth], await _storage.Chapters.GetByBookAsync(book.Id, Ct));

        await _storage.Captures.MoveAsync(captures[1].Id, 0, Ct);

        Assert.Equal([fourth, first, second, third], await _storage.Chapters.GetByBookAsync(book.Id, Ct));
    }

    [Fact]
    public async Task AddAsync_RejectsSecondChapterOfTheUserAtTheSameParagraph()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Chapters.AddAsync(left.Id, 0, "First", cancellationToken: Ct);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _storage.Chapters.AddAsync(left.Id, 0, "Second", cancellationToken: Ct));
    }

    [Fact]
    public async Task AddAsync_ReplacesASuggestionAtTheSameParagraph()
    {
        var (book, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Chapters.ReplaceSuggestionsAsync(book.Id, [new(left.Id, 0, "Suggested")], Ct);

        var chapter = await _storage.Chapters.AddAsync(left.Id, 0, "Chosen", cancellationToken: Ct);

        Assert.Equal([chapter], await _storage.Chapters.GetByBookAsync(book.Id, Ct));
    }

    [Fact]
    public async Task AddAsync_ThrowsForUnknownPage()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(() => _storage.Chapters.AddAsync(Guid.NewGuid(), 0, "Title", cancellationToken: Ct));
    }

    [Fact]
    public async Task AddAsync_RejectsNegativeParagraph()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _storage.Chapters.AddAsync(left.Id, -1, "Title", cancellationToken: Ct));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task AddAsync_RejectsBlankTitle(string title)
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);

        await Assert.ThrowsAsync<ArgumentException>(() => _storage.Chapters.AddAsync(left.Id, 0, title, cancellationToken: Ct));
    }

    [Fact]
    public async Task RenameAsync_ChangesTitleAndMakesASuggestionTheUsers()
    {
        var (book, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Chapters.ReplaceSuggestionsAsync(book.Id, [new(left.Id, 0, "Kapitel l")], Ct);
        var suggested = Assert.Single(await _storage.Chapters.GetByBookAsync(book.Id, Ct));

        var renamed = await _storage.Chapters.RenameAsync(suggested.Id, "Kapitel 1", Ct);
        await _storage.Chapters.ReplaceSuggestionsAsync(book.Id, [], Ct);

        Assert.Equal(suggested with { Title = "Kapitel 1", Source = ChapterSource.User }, renamed);
        Assert.Equal([renamed], await _storage.Chapters.GetByBookAsync(book.Id, Ct));
    }

    [Fact]
    public async Task RenameAsync_ThrowsForUnknownChapter()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(() => _storage.Chapters.RenameAsync(Guid.NewGuid(), "Title", Ct));
    }

    [Fact]
    public async Task SetLevelAsync_MakesASuggestionAPartOfTheUser()
    {
        var (book, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Chapters.ReplaceSuggestionsAsync(book.Id, [new(left.Id, 0, "The Return")], Ct);
        var suggested = Assert.Single(await _storage.Chapters.GetByBookAsync(book.Id, Ct));

        var part = await _storage.Chapters.SetLevelAsync(suggested.Id, ChapterLevel.Part, Ct);
        await _storage.Chapters.ReplaceSuggestionsAsync(book.Id, [], Ct);

        Assert.Equal(suggested with { Level = ChapterLevel.Part, Source = ChapterSource.User }, part);
        Assert.Equal([part], await _storage.Chapters.GetByBookAsync(book.Id, Ct));
    }

    [Fact]
    public async Task SetLevelAsync_ThrowsForUnknownChapterOrLevel()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        var chapter = await _storage.Chapters.AddAsync(left.Id, 0, "One", cancellationToken: Ct);

        await Assert.ThrowsAsync<EntityNotFoundException>(() => _storage.Chapters.SetLevelAsync(Guid.NewGuid(), ChapterLevel.Part, Ct));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _storage.Chapters.SetLevelAsync(chapter.Id, (ChapterLevel)7, Ct));
    }

    [Fact]
    public async Task AddAsync_StoresTheLevelOrTakesItFromTheSuggestionItReplaces()
    {
        var (book, _, left, right) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Chapters.ReplaceSuggestionsAsync(book.Id, [new(left.Id, 0, "Part One", ChapterLevel.Part)], Ct);

        var replacing = await _storage.Chapters.AddAsync(left.Id, 0, "Part One: Spring", cancellationToken: Ct);
        var part = await _storage.Chapters.AddAsync(right.Id, 0, "Part Two", ChapterLevel.Part, Ct);
        var chapter = await _storage.Chapters.AddAsync(right.Id, 1, "Chapter 5", cancellationToken: Ct);

        Assert.Equal(
            [ChapterLevel.Part, ChapterLevel.Part, ChapterLevel.Chapter],
            (await _storage.Chapters.GetByBookAsync(book.Id, Ct)).Select(stored => stored.Level));
        Assert.Equal(ChapterLevel.Part, replacing.Level);
        Assert.Equal(ChapterLevel.Part, part.Level);
        Assert.Equal(ChapterLevel.Chapter, chapter.Level);
    }

    [Fact]
    public async Task ReplaceSuggestionsAsync_StoresTheLevel()
    {
        var (book, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);

        await _storage.Chapters.ReplaceSuggestionsAsync(
            book.Id,
            [new(left.Id, 0, "Part One", ChapterLevel.Part), new(left.Id, 1, "Chapter 1")],
            Ct);

        Assert.Equal(
            [ChapterLevel.Part, ChapterLevel.Chapter],
            (await _storage.Chapters.GetByBookAsync(book.Id, Ct)).Select(chapter => chapter.Level));
    }

    [Fact]
    public async Task GetByBookAsync_ReadsALevelItDoesNotKnowAsChapter()
    {
        var (book, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Chapters.AddAsync(left.Id, 0, "One", ChapterLevel.Part, Ct);
        await ExecuteAsync("UPDATE chapters SET level = 9;");

        Assert.Equal(ChapterLevel.Chapter, Assert.Single(await _storage.Chapters.GetByBookAsync(book.Id, Ct)).Level);
    }

    [Fact]
    public async Task DeleteAsync_RemovesChapter()
    {
        var (book, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        var chapter = await _storage.Chapters.AddAsync(left.Id, 0, "One", cancellationToken: Ct);

        Assert.True(await _storage.Chapters.DeleteAsync(chapter.Id, Ct));
        Assert.False(await _storage.Chapters.DeleteAsync(chapter.Id, Ct));
        Assert.Empty(await _storage.Chapters.GetByBookAsync(book.Id, Ct));
    }

    [Fact]
    public async Task DeleteAsync_KeepsTheStartFromBeingSuggestedAgain()
    {
        var (book, _, left, right) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Chapters.ReplaceSuggestionsAsync(book.Id, [new(left.Id, 0, "Wrong"), new(right.Id, 0, "Right")], Ct);
        var wrong = (await _storage.Chapters.GetByBookAsync(book.Id, Ct))[0];

        await _storage.Chapters.DeleteAsync(wrong.Id, Ct);
        await _storage.Chapters.ReplaceSuggestionsAsync(book.Id, [new(left.Id, 0, "Wrong"), new(right.Id, 0, "Right")], Ct);

        var chapter = Assert.Single(await _storage.Chapters.GetByBookAsync(book.Id, Ct));
        Assert.Equal("Right", chapter.Title);
    }

    [Fact]
    public async Task AddAsync_AllowsAStartTheUserDeletedBefore()
    {
        var (book, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        var deleted = await _storage.Chapters.AddAsync(left.Id, 0, "One", cancellationToken: Ct);
        await _storage.Chapters.DeleteAsync(deleted.Id, Ct);

        var added = await _storage.Chapters.AddAsync(left.Id, 0, "One again", cancellationToken: Ct);
        await _storage.Chapters.DeleteAsync(added.Id, Ct);
        await _storage.Chapters.AddAsync(left.Id, 0, "Once more", cancellationToken: Ct);

        Assert.Equal("Once more", Assert.Single(await _storage.Chapters.GetByBookAsync(book.Id, Ct)).Title);
    }

    [Fact]
    public async Task ReplaceSuggestionsAsync_ReplacesOldSuggestionsAndKeepsTheUsersChapters()
    {
        var (book, _, left, right) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        var chosen = await _storage.Chapters.AddAsync(left.Id, 0, "Chosen", cancellationToken: Ct);
        await _storage.Chapters.ReplaceSuggestionsAsync(book.Id, [new(right.Id, 0, "Old")], Ct);

        await _storage.Chapters.ReplaceSuggestionsAsync(book.Id, [new(left.Id, 0, "Clash"), new(right.Id, 1, "New")], Ct);

        var chapters = await _storage.Chapters.GetByBookAsync(book.Id, Ct);
        Assert.Equal(2, chapters.Count);
        Assert.Equal(chosen, chapters[0]);
        Assert.Equal((right.Id, 1, "New", ChapterSource.Suggested), (chapters[1].StartPageId, chapters[1].StartParagraph, chapters[1].Title, chapters[1].Source));
    }

    [Fact]
    public async Task ReplaceSuggestionsAsync_SkipsPagesOfOtherBooksDuplicatesAndInvalidEntries()
    {
        var (book, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        var (other, _, foreignPage, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct, "Other");

        await _storage.Chapters.ReplaceSuggestionsAsync(
            book.Id,
            [new(foreignPage.Id, 0, "Foreign"), new(Guid.NewGuid(), 0, "Gone"), new(left.Id, 0, "First"), new(left.Id, 0, "Twice"), new(left.Id, -1, "Negative"), new(left.Id, 2, " ")],
            Ct);

        Assert.Equal("First", Assert.Single(await _storage.Chapters.GetByBookAsync(book.Id, Ct)).Title);
        Assert.Empty(await _storage.Chapters.GetByBookAsync(other.Id, Ct));
    }

    [Fact]
    public async Task ReplaceSuggestionsAsync_LeavesOtherBooksUntouched()
    {
        var (book, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        var (other, _, otherPage, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct, "Other");
        await _storage.Chapters.ReplaceSuggestionsAsync(other.Id, [new(otherPage.Id, 0, "Other")], Ct);

        await _storage.Chapters.ReplaceSuggestionsAsync(book.Id, [new(left.Id, 0, "Mine")], Ct);

        Assert.Equal("Other", Assert.Single(await _storage.Chapters.GetByBookAsync(other.Id, Ct)).Title);
    }

    [Fact]
    public async Task Chapter_IsDeletedWithItsStartPage()
    {
        var (book, capture, _, right) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Chapters.AddAsync(right.Id, 0, "Starts on the right page", cancellationToken: Ct);

        await _storage.Pages.SetPagesForCaptureAsync(capture.Id, [PageSide.Left], Ct);

        Assert.Empty(await _storage.Chapters.GetByBookAsync(book.Id, Ct));
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new SqliteConnection($"Data Source={Path.Combine(_storage.RootDirectory, "bindery.db")}");
        await connection.OpenAsync(Ct);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(Ct);
    }
}
