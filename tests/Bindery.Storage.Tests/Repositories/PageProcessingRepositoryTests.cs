using Bindery.Core.Models;
using Bindery.Core.Ocr;
using Bindery.Core.Processing;
using Bindery.Storage.Tests.Infrastructure;

namespace Bindery.Storage.Tests.Repositories;

public sealed class PageProcessingRepositoryTests : IDisposable
{
    private readonly TestStorage _storage = new();

    private static readonly OcrResult _layout = TestData.Layout("Recognized");

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _storage.Dispose();

    [Fact]
    public async Task ClaimNextAsync_TakesPagesInReadingOrderAndMarksThemProcessing()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);
        var captures = await TestData.AppendCapturesAsync(_storage, book.Id, 2, Ct);
        await _storage.Pages.SetPagesForCaptureAsync(captures[1].Id, [PageSide.Left, PageSide.Right], Ct);
        await _storage.Pages.SetPagesForCaptureAsync(captures[0].Id, [PageSide.Left, PageSide.Right], Ct);

        var claimed = new List<Page>();

        while (await _storage.Processing.ClaimNextAsync(null, Ct) is { } page)
        {
            claimed.Add(page);
        }

        Assert.Equal(
            [(captures[0].Id, PageSide.Left), (captures[0].Id, PageSide.Right), (captures[1].Id, PageSide.Left), (captures[1].Id, PageSide.Right)],
            claimed.Select(page => (page.CaptureId, page.Side)));
        Assert.All(claimed, page => Assert.Equal(PageProcessingState.Processing, page.ProcessingState));
        Assert.All(await _storage.Pages.GetByBookAsync(book.Id, Ct), page => Assert.Equal(PageProcessingState.Processing, page.ProcessingState));
    }

    [Fact]
    public async Task ClaimNextAsync_FollowsTheCurrentReadingOrderAfterReordering()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);
        var captures = await TestData.AppendCapturesAsync(_storage, book.Id, 3, Ct, CaptureMode.SinglePage);

        foreach (var capture in captures)
        {
            await _storage.Pages.SetPagesForCaptureAsync(capture.Id, [PageSide.Single], Ct);
        }

        await _storage.Captures.MoveAsync(captures[2].Id, 0, Ct);

        var first = await _storage.Processing.ClaimNextAsync(null, Ct);

        Assert.Equal(captures[2].Id, first?.CaptureId);
    }

    [Fact]
    public async Task ClaimNextAsync_PrefersTheGivenBookThenTheOldestBook()
    {
        var (older, _, olderLeft, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct, "Older");
        _storage.Clock.Advance(TimeSpan.FromMinutes(1));
        var (newer, _, newerLeft, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct, "Newer");

        var preferred = await _storage.Processing.ClaimNextAsync(newer.Id, Ct);
        var next = await _storage.Processing.ClaimNextAsync(null, Ct);

        Assert.Equal(newerLeft.Id, preferred?.Id);
        Assert.Equal(olderLeft.Id, next?.Id);
        Assert.Equal(older.Id, next?.BookId);
    }

    [Fact]
    public async Task ClaimNextAsync_ReturnsNullWhenNothingIsPending()
    {
        await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await ClaimAllAsync();

        Assert.Null(await _storage.Processing.ClaimNextAsync(null, Ct));
    }

    [Fact]
    public async Task ClaimNextAsync_NeverHandsOutAPageTwiceWhenClaimedConcurrently()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);
        var captures = await TestData.AppendCapturesAsync(_storage, book.Id, 20, Ct);

        foreach (var capture in captures)
        {
            await _storage.Pages.SetPagesForCaptureAsync(capture.Id, [PageSide.Left, PageSide.Right], Ct);
        }

        var workers = Enumerable.Range(0, 4).Select(_ => Task.Run(ClaimAllAsync, Ct));
        var claimed = (await Task.WhenAll(workers)).SelectMany(ids => ids).ToList();

        Assert.Equal(40, claimed.Count);
        Assert.Equal(40, claimed.Distinct().Count());
    }

    [Fact]
    public async Task CompleteAsync_StoresTheTextAndCompletesThePage()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Processing.ClaimNextAsync(null, Ct);

        var completed = await _storage.Processing.CompleteAsync(left.Id, TestData.Recognition("Recognized", 0.9, _layout), Ct);

        Assert.True(completed);
        Assert.Equal(PageProcessingState.Completed, (await _storage.Pages.GetAsync(left.Id, Ct))?.ProcessingState);
        var text = await _storage.Texts.GetAsync(left.Id, Ct);
        Assert.Equal("Recognized", text?.Text);
        Assert.Equal(PageTextSource.Ocr, text?.Source);
        Assert.Equal(0.9, text?.Confidence);
    }

    [Fact]
    public async Task CompleteAsync_StoresTheLayout()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Processing.ClaimNextAsync(null, Ct);

        await _storage.Processing.CompleteAsync(left.Id, TestData.Recognition("Recognized", 0.9, _layout), Ct);

        var layout = await _storage.Layouts.GetAsync(left.Id, Ct);
        Assert.Equal("Recognized", layout?.Text);
    }

    [Fact]
    public async Task CompleteAsync_ReplacesTheLayoutEvenWhenTheUserEditedTheText()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Texts.SaveAsync(left.Id, "Corrected by hand", PageTextSource.UserEdited, null, Ct);
        await _storage.Processing.ClaimNextAsync(null, Ct);

        await _storage.Processing.CompleteAsync(left.Id, TestData.Recognition("Recognized again", 0.7, TestData.Layout("Recognized again")), Ct);

        Assert.Equal("Recognized again", (await _storage.Layouts.GetAsync(left.Id, Ct))?.Text);
        Assert.Equal("Corrected by hand", (await _storage.Texts.GetAsync(left.Id, Ct))?.Text);
    }

    [Fact]
    public async Task CompleteAsync_StoresTheSuggestedRole()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Processing.ClaimNextAsync(null, Ct);

        await _storage.Processing.CompleteAsync(left.Id, TestData.Recognition("Map", null, _layout, PageRole.Illustration), Ct);

        var page = await _storage.Pages.GetAsync(left.Id, Ct);
        Assert.Equal(PageRole.Illustration, page!.Role);
        Assert.Equal(PageRoleSource.Suggested, page.RoleSource);
    }

    [Fact]
    public async Task CompleteAsync_ReplacesAnEarlierSuggestion()
    {
        var (_, capture, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Processing.ClaimNextAsync(null, Ct);
        await _storage.Processing.CompleteAsync(left.Id, TestData.Recognition("Map", null, _layout, PageRole.Illustration), Ct);
        await _storage.Pages.SetPagesForCaptureAsync(capture.Id, [PageSide.Left, PageSide.Right], Ct);
        await _storage.Processing.ClaimNextAsync(null, Ct);

        await _storage.Processing.CompleteAsync(left.Id, TestData.Recognition("Text", null, _layout), Ct);

        Assert.Equal(PageRole.Text, (await _storage.Pages.GetAsync(left.Id, Ct))!.Role);
    }

    [Fact]
    public async Task CompleteAsync_KeepsTheRoleTheUserChose()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Pages.SetRoleAsync(left.Id, PageRole.Skip, Ct);
        await _storage.Processing.ClaimNextAsync(null, Ct);

        await _storage.Processing.CompleteAsync(left.Id, TestData.Recognition("Contents", null, _layout, PageRole.Contents), Ct);

        var page = await _storage.Pages.GetAsync(left.Id, Ct);
        Assert.Equal(PageRole.Skip, page!.Role);
        Assert.Equal(PageRoleSource.User, page.RoleSource);
    }

    [Fact]
    public async Task CompleteAsync_StoresTheDerivationVersion()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Processing.ClaimNextAsync(null, Ct);

        await _storage.Processing.CompleteAsync(left.Id, TestData.Recognition("Text", null, _layout, derivationVersion: 2), Ct);

        Assert.Empty(await _storage.Derivations.GetOutdatedAsync(2, 10, Ct));
        Assert.Equal([left.Id], (await _storage.Derivations.GetOutdatedAsync(3, 10, Ct)).Select(page => page.PageId));
    }

    [Fact]
    public async Task CompleteAsync_StoresTheDerivationVersionEvenWhenTheUserEditedTheText()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Texts.SaveAsync(left.Id, "Corrected by hand", PageTextSource.UserEdited, null, Ct);
        await _storage.Processing.ClaimNextAsync(null, Ct);

        await _storage.Processing.CompleteAsync(left.Id, TestData.Recognition("Text", null, _layout, derivationVersion: 2), Ct);

        Assert.Empty(await _storage.Derivations.GetOutdatedAsync(2, 10, Ct));
    }

    [Fact]
    public async Task CompleteAsync_RejectsANegativeDerivationVersion()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Processing.ClaimNextAsync(null, Ct);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => _storage.Processing.CompleteAsync(left.Id, TestData.Recognition("Text", null, _layout, derivationVersion: -1), Ct));
    }

    [Fact]
    public async Task CompleteAsync_RejectsAnUndefinedRole()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Processing.ClaimNextAsync(null, Ct);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => _storage.Processing.CompleteAsync(left.Id, TestData.Recognition("Text", null, _layout, (PageRole)42), Ct));
    }

    [Fact]
    public async Task CompleteAsync_DiscardsTheResultOfAPageThatWasResetMeanwhile()
    {
        var (_, capture, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Processing.ClaimNextAsync(null, Ct);

        // E.g. the split line changed while the page was being recognized.
        await _storage.Pages.SetPagesForCaptureAsync(capture.Id, [PageSide.Left, PageSide.Right], Ct);
        var completed = await _storage.Processing.CompleteAsync(left.Id, TestData.Recognition("Outdated", 0.9, _layout), Ct);

        Assert.False(completed);
        Assert.Equal(PageProcessingState.Pending, (await _storage.Pages.GetAsync(left.Id, Ct))?.ProcessingState);
        Assert.Null(await _storage.Texts.GetAsync(left.Id, Ct));
        Assert.Null(await _storage.Layouts.GetAsync(left.Id, Ct));
    }

    [Fact]
    public async Task CompleteAsync_ReturnsFalseForADeletedPage()
    {
        var (_, capture, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Processing.ClaimNextAsync(null, Ct);
        await _storage.Captures.DeleteAsync(capture.Id, Ct);

        Assert.False(await _storage.Processing.CompleteAsync(left.Id, TestData.Recognition("Gone", null, _layout), Ct));
    }

    [Fact]
    public async Task CompleteAsync_KeepsTextTheUserEdited()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Texts.SaveAsync(left.Id, "Corrected by hand", PageTextSource.UserEdited, null, Ct);
        await _storage.Processing.ClaimNextAsync(null, Ct);

        var completed = await _storage.Processing.CompleteAsync(left.Id, TestData.Recognition("Recognized again", 0.7, _layout), Ct);

        Assert.True(completed);
        var text = await _storage.Texts.GetAsync(left.Id, Ct);
        Assert.Equal("Corrected by hand", text?.Text);
        Assert.Equal(PageTextSource.UserEdited, text?.Source);
    }

    [Fact]
    public async Task CompleteAsync_ReplacesAnEarlierRecognition()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Texts.SaveAsync(left.Id, "Old recognition", PageTextSource.Ocr, 0.5, Ct);
        await _storage.Processing.ClaimNextAsync(null, Ct);

        await _storage.Processing.CompleteAsync(left.Id, TestData.Recognition("New recognition", 0.8, _layout), Ct);

        Assert.Equal("New recognition", (await _storage.Texts.GetAsync(left.Id, Ct))?.Text);
    }

    [Fact]
    public async Task FailAsync_MarksAProcessingPageFailed()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Processing.ClaimNextAsync(null, Ct);

        var failed = await _storage.Processing.FailAsync(left.Id, "Unreadable image", Ct);

        var page = await _storage.Pages.GetAsync(left.Id, Ct);
        Assert.True(failed);
        Assert.Equal(PageProcessingState.Failed, page?.ProcessingState);
        Assert.Equal("Unreadable image", page?.ProcessingError);
    }

    [Fact]
    public async Task FailAsync_LeavesAPendingPageAlone()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);

        Assert.False(await _storage.Processing.FailAsync(left.Id, "Too late", Ct));
        Assert.Equal(PageProcessingState.Pending, (await _storage.Pages.GetAsync(left.Id, Ct))?.ProcessingState);
    }

    [Fact]
    public async Task ResetInterruptedAsync_ReturnsProcessingPagesToPending()
    {
        var (_, _, left, right) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Processing.ClaimNextAsync(null, Ct);
        await _storage.Processing.CompleteAsync(left.Id, TestData.Recognition("Done", null, _layout), Ct);
        await _storage.Processing.ClaimNextAsync(null, Ct);

        var reset = await _storage.Processing.ResetInterruptedAsync(Ct);

        Assert.Equal(1, reset);
        Assert.Equal(PageProcessingState.Completed, (await _storage.Pages.GetAsync(left.Id, Ct))?.ProcessingState);
        Assert.Equal(PageProcessingState.Pending, (await _storage.Pages.GetAsync(right.Id, Ct))?.ProcessingState);
    }

    [Fact]
    public async Task RetryFailedAsync_QueuesOnlyTheFailedPagesOfTheBook()
    {
        var (book, _, left, right) = await TestData.CreateBookWithPagesAsync(_storage, Ct, "Book");
        var (_, _, otherLeft, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct, "Other");
        await FailAllAsync();

        var retried = await _storage.Processing.RetryFailedAsync(book.Id, Ct);

        Assert.Equal(2, retried);
        Assert.Equal(PageProcessingState.Pending, (await _storage.Pages.GetAsync(left.Id, Ct))?.ProcessingState);
        Assert.Null((await _storage.Pages.GetAsync(right.Id, Ct))?.ProcessingError);
        Assert.Equal(PageProcessingState.Failed, (await _storage.Pages.GetAsync(otherLeft.Id, Ct))?.ProcessingState);
    }

    [Fact]
    public async Task GetProgressAsync_CountsPagesByState()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);
        var captures = await TestData.AppendCapturesAsync(_storage, book.Id, 2, Ct);
        await _storage.Pages.SetPagesForCaptureAsync(captures[0].Id, [PageSide.Left, PageSide.Right], Ct);
        await _storage.Pages.SetPagesForCaptureAsync(captures[1].Id, [PageSide.Left, PageSide.Right], Ct);
        var first = await _storage.Processing.ClaimNextAsync(null, Ct);
        await _storage.Processing.CompleteAsync(first!.Id, TestData.Recognition("Text", null, _layout), Ct);
        var second = await _storage.Processing.ClaimNextAsync(null, Ct);
        await _storage.Processing.FailAsync(second!.Id, "Broken", Ct);
        await _storage.Processing.ClaimNextAsync(null, Ct);

        var progress = await _storage.Processing.GetProgressAsync(book.Id, Ct);

        Assert.Equal(new BookProcessingProgress(4, 1, 1), progress);
        Assert.Equal(2, progress.Remaining);
        Assert.Equal(25, progress.Percent);
    }

    [Fact]
    public async Task GetProgressAsync_ReturnsNoneForABookWithoutPages()
    {
        var book = await _storage.Books.CreateAsync("Empty", Ct);

        Assert.Equal(BookProcessingProgress.None, await _storage.Processing.GetProgressAsync(book.Id, Ct));
    }

    [Fact]
    public async Task GetCapturesWithoutPagesAsync_ReturnsOnlyCapturesThatNeedSplitting()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);
        var captures = await TestData.AppendCapturesAsync(_storage, book.Id, 3, Ct);
        await _storage.Pages.SetPagesForCaptureAsync(captures[1].Id, [PageSide.Left, PageSide.Right], Ct);

        var withoutPages = await _storage.Processing.GetCapturesWithoutPagesAsync(Ct);

        Assert.Equal([captures[0].Id, captures[2].Id], withoutPages.Select(capture => capture.Id));
    }

    private async Task<List<Guid>> ClaimAllAsync()
    {
        var claimed = new List<Guid>();

        while (await _storage.Processing.ClaimNextAsync(null, Ct) is { } page)
        {
            claimed.Add(page.Id);
        }

        return claimed;
    }

    private async Task FailAllAsync()
    {
        foreach (var pageId in await ClaimAllAsync())
        {
            await _storage.Processing.FailAsync(pageId, "Broken", Ct);
        }
    }
}
