using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Core.Ocr;
using Bindery.Storage.Tests.Infrastructure;
using Microsoft.Data.Sqlite;

namespace Bindery.Storage.Tests.Repositories;

public sealed class PagePictureRepositoryTests : IDisposable
{
    private static readonly OcrResult _layout = TestData.Layout("Recognized");
    private static readonly PictureRegion _top = new(0.1, 0.05, 0.8, 0.3);
    private static readonly PictureRegion _bottom = new(0.1, 0.6, 0.8, 0.3);

    private readonly TestStorage _storage = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _storage.Dispose();

    [Fact]
    public async Task CompleteAsync_StoresThePicturesFoundWhileProcessing()
    {
        var (book, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);

        await CompleteAllAsync(pictures: [_bottom, _top], version: 1);

        var pictures = await _storage.Pictures.GetForBookAsync(book.Id, Ct);
        var onLeft = pictures.Where(picture => picture.PageId == left.Id).ToList();
        Assert.Equal([_top, _bottom], onLeft.Select(picture => picture.Region));
        Assert.All(onLeft, picture => Assert.Equal(PictureSource.Suggested, picture.Source));
        Assert.All(onLeft, picture => Assert.False(picture.IsDismissed));
        Assert.Empty(await _storage.Pictures.GetOutdatedAsync(1, 10, Ct));
    }

    [Fact]
    public async Task CompleteAsync_WithoutASearchLeavesThePageOutdated()
    {
        var (_, _, left, right) = await TestData.CreateBookWithPagesAsync(_storage, Ct);

        await CompleteAllAsync(pictures: null, version: 0);

        var outdated = await _storage.Pictures.GetOutdatedAsync(1, 10, Ct);
        Assert.Equal([left.Id, right.Id], outdated.Select(page => page.PageId));
    }

    [Fact]
    public async Task GetForPageAsync_ReturnsOnlyThatPagesPicturesFromTopToBottom()
    {
        var (_, _, left, right) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await CompleteAllAsync(pictures: null, version: 0);
        await _storage.Pictures.ReplaceAsync(left.Id, [_bottom, _top], 1, Ct);
        await _storage.Pictures.ReplaceAsync(right.Id, [_top], 1, Ct);

        var pictures = await _storage.Pictures.GetForPageAsync(left.Id, Ct);

        Assert.Equal([_top, _bottom], pictures.Select(picture => picture.Region));
        Assert.All(pictures, picture => Assert.Equal(left.Id, picture.PageId));
    }

    [Fact]
    public async Task GetOutdatedAsync_ReturnsIllustrationPagesButSkipsPagesNotYetRecognized()
    {
        await TestData.CreateBookWithPagesAsync(_storage, Ct);
        var claimed = await _storage.Processing.ClaimNextAsync(null, Ct);

        // The first page becomes an illustration page, the second one is still waiting.
        await _storage.Processing.CompleteAsync(claimed!.Id, TestData.Recognition("Map", 0.9, _layout, PageRole.Illustration), Ct);

        Assert.Equal([claimed.Id], (await _storage.Pictures.GetOutdatedAsync(1, 10, Ct)).Select(page => page.PageId));
    }

    [Fact]
    public async Task GetOutdatedAsync_SkipsContentsPages()
    {
        await TestData.CreateBookWithPagesAsync(_storage, Ct);
        var first = await _storage.Processing.ClaimNextAsync(null, Ct);
        await _storage.Processing.CompleteAsync(first!.Id, TestData.Recognition("Contents", 0.9, _layout, PageRole.Contents), Ct);
        var second = await _storage.Processing.ClaimNextAsync(null, Ct);
        await _storage.Processing.CompleteAsync(second!.Id, TestData.Recognition("Text", 0.9, _layout, PageRole.Text), Ct);

        Assert.Equal([second.Id], (await _storage.Pictures.GetOutdatedAsync(1, 10, Ct)).Select(page => page.PageId));
    }

    [Fact]
    public async Task GetOutdatedAsync_ReturnsAtMostTheLimit()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await CompleteAllAsync(pictures: null, version: 0);

        Assert.Equal(left.Id, Assert.Single(await _storage.Pictures.GetOutdatedAsync(1, 1, Ct)).PageId);
    }

    [Fact]
    public async Task ReplaceAsync_ReplacesTheSuggestedPicturesAndRecordsTheVersion()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await CompleteAllAsync(pictures: [_top], version: 1);

        var replaced = await _storage.Pictures.ReplaceAsync(left.Id, [_bottom], 2, Ct);

        Assert.True(replaced);
        var picture = Assert.Single(await _storage.Pictures.GetForPageAsync(left.Id, Ct));
        Assert.Equal(_bottom, picture.Region);
        Assert.DoesNotContain(left.Id, (await _storage.Pictures.GetOutdatedAsync(2, 10, Ct)).Select(page => page.PageId));
    }

    [Fact]
    public async Task ReplaceAsync_LeavesTheSameSuggestionsAloneSoTheEbookStaysCurrent()
    {
        var (book, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await CompleteAllAsync(pictures: [_top, _bottom], version: 1);
        var before = await _storage.Pictures.GetForPageAsync(left.Id, Ct);
        var contentVersion = (await _storage.Versions.GetAsync(book.Id, Ct))!.ContentVersion;

        var replaced = await _storage.Pictures.ReplaceAsync(left.Id, [_bottom, _top], 2, Ct);

        Assert.True(replaced);
        Assert.Equal(before, await _storage.Pictures.GetForPageAsync(left.Id, Ct));
        Assert.Equal(contentVersion, (await _storage.Versions.GetAsync(book.Id, Ct))!.ContentVersion);
        Assert.DoesNotContain(left.Id, (await _storage.Pictures.GetOutdatedAsync(2, 10, Ct)).Select(page => page.PageId));
    }

    [Fact]
    public async Task ReplaceAsync_DoesNothingForAPageSearchedWithTheSameOrNewerRules()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await CompleteAllAsync(pictures: [_top], version: 2);

        Assert.False(await _storage.Pictures.ReplaceAsync(left.Id, [_bottom], 2, Ct));
        Assert.Equal(_top, Assert.Single(await _storage.Pictures.GetForPageAsync(left.Id, Ct)).Region);
    }

    [Fact]
    public async Task ReplaceAsync_DoesNothingForAPageThatIsNotRecognized()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);

        Assert.False(await _storage.Pictures.ReplaceAsync(left.Id, [_top], 1, Ct));
        Assert.Empty(await _storage.Pictures.GetForPageAsync(left.Id, Ct));
    }

    [Fact]
    public async Task ReplaceAsync_KeepsPicturesTheUserMarkedOrDismissed()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await CompleteAllAsync(pictures: [_top, _bottom], version: 1);
        var pictures = await _storage.Pictures.GetForPageAsync(left.Id, Ct);
        await ExecuteAsync($"UPDATE page_pictures SET dismissed = 1 WHERE id = '{pictures[0].Id}';");
        await ExecuteAsync($"UPDATE page_pictures SET source = 1 WHERE id = '{pictures[1].Id}';");

        await _storage.Pictures.ReplaceAsync(left.Id, [_top, _bottom, new(0.1, 0.4, 0.8, 0.1)], 2, Ct);

        var kept = await _storage.Pictures.GetForPageAsync(left.Id, Ct);
        Assert.Equal(3, kept.Count);
        Assert.True(kept.Single(picture => picture.Id == pictures[0].Id).IsDismissed);
        Assert.Equal(PictureSource.User, kept.Single(picture => picture.Id == pictures[1].Id).Source);
    }

    [Fact]
    public async Task MarkAsync_RecordsTheVersionAndKeepsThePictures()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await CompleteAllAsync(pictures: [_top], version: 1);

        await _storage.Pictures.MarkAsync(left.Id, 2, Ct);

        Assert.DoesNotContain(left.Id, (await _storage.Pictures.GetOutdatedAsync(2, 10, Ct)).Select(page => page.PageId));
        Assert.Equal(_top, Assert.Single(await _storage.Pictures.GetForPageAsync(left.Id, Ct)).Region);
    }

    [Fact]
    public async Task ChangingThePicturesMakesTheEbookOutdated()
    {
        var (book, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await CompleteAllAsync(pictures: null, version: 0);
        var before = (await _storage.Versions.GetAsync(book.Id, Ct))!.ContentVersion;

        await _storage.Pictures.ReplaceAsync(left.Id, [_top], 1, Ct);

        Assert.True((await _storage.Versions.GetAsync(book.Id, Ct))!.ContentVersion > before);
    }

    [Fact]
    public async Task DeletingAPageDeletesItsPictures()
    {
        var (book, capture, _, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await CompleteAllAsync(pictures: [_top], version: 1);

        await _storage.Captures.DeleteAsync(capture.Id, Ct);

        Assert.Empty(await _storage.Pictures.GetForBookAsync(book.Id, Ct));
    }

    private async Task CompleteAllAsync(IReadOnlyList<PictureRegion>? pictures, int version)
    {
        while (await _storage.Processing.ClaimNextAsync(null, Ct) is { } page)
        {
            var recognition = TestData.Recognition("Recognized", 0.9, _layout, pictures: pictures, pictureVersion: version);
            await _storage.Processing.CompleteAsync(page.Id, recognition, Ct);
        }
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
