using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Storage.Tests.Infrastructure;

namespace Bindery.Storage.Tests.Repositories;

public sealed class PageRepositoryTests : IDisposable
{
    private readonly TestStorage _storage = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _storage.Dispose();

    [Fact]
    public async Task SetPagesForCaptureAsync_DoublePage_CreatesPendingLeftAndRightPages()
    {
        var (book, capture, left, right) = await TestData.CreateBookWithPagesAsync(_storage, Ct);

        Assert.Equal(PageSide.Left, left.Side);
        Assert.Equal(PageSide.Right, right.Side);
        Assert.All([left, right], page => Assert.Equal(PageProcessingState.Pending, page.ProcessingState));
        Assert.All([left, right], page => Assert.Equal(capture.Id, page.CaptureId));
        Assert.All([left, right], page => Assert.Equal(book.Id, page.BookId));
    }

    [Fact]
    public async Task GetByCaptureAsync_ReturnsThePagesOfTheCaptureInReadingOrder()
    {
        var (_, capture, left, right) = await TestData.CreateBookWithPagesAsync(_storage, Ct);

        var pages = await _storage.Pages.GetByCaptureAsync(capture.Id, Ct);

        Assert.Equal([left, right], pages);
    }

    [Fact]
    public async Task GetByCaptureAsync_IsEmptyForACaptureWithoutPages()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);
        var captures = await TestData.AppendCapturesAsync(_storage, book.Id, 1, Ct);

        Assert.Empty(await _storage.Pages.GetByCaptureAsync(captures[0].Id, Ct));
    }

    [Fact]
    public async Task GetByBookAsync_ReturnsReadingOrderAcrossCaptures()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);
        var captures = await TestData.AppendCapturesAsync(_storage, book.Id, 3, Ct);
        var cover = await _storage.Pages.SetPagesForCaptureAsync(captures[0].Id, [PageSide.Single], Ct);
        var spread = await _storage.Pages.SetPagesForCaptureAsync(captures[1].Id, [PageSide.Right, PageSide.Left], Ct);
        var last = await _storage.Pages.SetPagesForCaptureAsync(captures[2].Id, [PageSide.Left], Ct);

        var pages = await _storage.Pages.GetByBookAsync(book.Id, Ct);

        Assert.Equal(
            [cover[0].Id, spread[0].Id, spread[1].Id, last[0].Id],
            pages.Select(page => page.Id));
        Assert.Equal(PageSide.Left, spread[0].Side);
    }

    [Fact]
    public async Task GetByBookAsync_FollowsCaptureReordering()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);
        var captures = await TestData.AppendCapturesAsync(_storage, book.Id, 2, Ct);
        var first = await _storage.Pages.SetPagesForCaptureAsync(captures[0].Id, [PageSide.Single], Ct);
        var second = await _storage.Pages.SetPagesForCaptureAsync(captures[1].Id, [PageSide.Single], Ct);

        await _storage.Captures.MoveAsync(captures[1].Id, 0, Ct);

        var pages = await _storage.Pages.GetByBookAsync(book.Id, Ct);
        Assert.Equal([second[0].Id, first[0].Id], pages.Select(page => page.Id));
    }

    [Fact]
    public async Task SetPagesForCaptureAsync_KeepsIdsOfKeptSidesAndResetsTheirState()
    {
        var (_, capture, left, right) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Pages.UpdateProcessingStateAsync(left.Id, PageProcessingState.Failed, "blurry", Ct);

        var pages = await _storage.Pages.SetPagesForCaptureAsync(capture.Id, [PageSide.Left, PageSide.Right], Ct);

        Assert.Equal([left.Id, right.Id], pages.Select(page => page.Id));
        Assert.Equal(PageProcessingState.Pending, pages[0].ProcessingState);
        Assert.Null(pages[0].ProcessingError);
    }

    [Fact]
    public async Task SetPagesForCaptureAsync_SwitchToSinglePage_ReplacesPagesAndDeletesTheirFiles()
    {
        var (book, capture, left, right) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        using (var image = TestData.Image())
        {
            await _storage.Files.WriteFileAsync(book.Id, BookFileKind.Page, left.Id, ".png", image, Ct);
        }

        var pages = await _storage.Pages.SetPagesForCaptureAsync(capture.Id, [PageSide.Single], Ct);

        var single = Assert.Single(pages);
        Assert.Equal(PageSide.Single, single.Side);
        Assert.DoesNotContain(single.Id, new[] { left.Id, right.Id });
        Assert.Null(await _storage.Pages.GetAsync(left.Id, Ct));
        Assert.Null(_storage.Files.FindFile(book.Id, BookFileKind.Page, left.Id));
    }

    [Fact]
    public async Task SetPagesForCaptureAsync_RemovingOneSide_KeepsTheOther()
    {
        var (_, capture, left, right) = await TestData.CreateBookWithPagesAsync(_storage, Ct);

        var pages = await _storage.Pages.SetPagesForCaptureAsync(capture.Id, [PageSide.Left], Ct);

        Assert.Equal(left.Id, Assert.Single(pages).Id);
        Assert.Null(await _storage.Pages.GetAsync(right.Id, Ct));
    }

    public static TheoryData<PageSide[]> InvalidSides => new()
    {
        Array.Empty<PageSide>(),
        new[] { PageSide.Single, PageSide.Left },
        new[] { PageSide.Left, PageSide.Left },
        new[] { (PageSide)99 },
    };

    [Theory]
    [MemberData(nameof(InvalidSides))]
    public async Task SetPagesForCaptureAsync_RejectsInvalidSides(PageSide[] sides)
    {
        var (_, capture, _, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);

        await Assert.ThrowsAsync<ArgumentException>(() => _storage.Pages.SetPagesForCaptureAsync(capture.Id, sides, Ct));
    }

    [Fact]
    public async Task SetPagesForCaptureAsync_ThrowsForUnknownCapture()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(
            () => _storage.Pages.SetPagesForCaptureAsync(Guid.NewGuid(), [PageSide.Single], Ct));
    }

    [Fact]
    public async Task SetPagesForCaptureAsync_CreatesTextPagesWithASuggestedRole()
    {
        var (_, _, left, right) = await TestData.CreateBookWithPagesAsync(_storage, Ct);

        Assert.All([left, right], page => Assert.Equal(PageRole.Text, page.Role));
        Assert.All([left, right], page => Assert.Equal(PageRoleSource.Suggested, page.RoleSource));
    }

    [Fact]
    public async Task SetRoleAsync_StoresTheRoleAsTheUsersChoice()
    {
        var (_, _, left, right) = await TestData.CreateBookWithPagesAsync(_storage, Ct);

        await _storage.Pages.SetRoleAsync(left.Id, PageRole.Contents, Ct);

        Assert.Equal(left with { Role = PageRole.Contents, RoleSource = PageRoleSource.User }, await _storage.Pages.GetAsync(left.Id, Ct));
        Assert.Equal(right, await _storage.Pages.GetAsync(right.Id, Ct));
    }

    [Fact]
    public async Task SetRoleAsync_KeepsTheTextAndTheProcessingState()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Processing.ClaimNextAsync(null, Ct);
        await _storage.Processing.CompleteAsync(left.Id, TestData.Recognition("Recognized", 0.9, TestData.Layout("Recognized")), Ct);

        await _storage.Pages.SetRoleAsync(left.Id, PageRole.Skip, Ct);

        var page = await _storage.Pages.GetAsync(left.Id, Ct);
        Assert.Equal(PageProcessingState.Completed, page!.ProcessingState);
        Assert.Equal("Recognized", (await _storage.Texts.GetAsync(left.Id, Ct))!.Text);
    }

    [Fact]
    public async Task SetPagesForCaptureAsync_KeepsTheRoleOfKeptSides()
    {
        var (_, capture, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Pages.SetRoleAsync(left.Id, PageRole.Illustration, Ct);

        var pages = await _storage.Pages.SetPagesForCaptureAsync(capture.Id, [PageSide.Left, PageSide.Right], Ct);

        Assert.Equal(PageRole.Illustration, pages[0].Role);
        Assert.Equal(PageRoleSource.User, pages[0].RoleSource);
    }

    [Fact]
    public async Task SetRoleAsync_ThrowsForUnknownPage()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(
            () => _storage.Pages.SetRoleAsync(Guid.CreateVersion7(), PageRole.Skip, Ct));
    }

    [Fact]
    public async Task SetRoleAsync_RejectsAnUndefinedRole()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => _storage.Pages.SetRoleAsync(left.Id, (PageRole)42, Ct));
    }

    [Fact]
    public async Task UpdateProcessingStateAsync_StoresStateAndError()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);

        await _storage.Pages.UpdateProcessingStateAsync(left.Id, PageProcessingState.Failed, "OCR timeout", Ct);

        var stored = await _storage.Pages.GetAsync(left.Id, Ct);
        Assert.Equal(PageProcessingState.Failed, stored?.ProcessingState);
        Assert.Equal("OCR timeout", stored?.ProcessingError);
    }

    [Fact]
    public async Task UpdateProcessingStateAsync_ThrowsForUnknownPage()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(
            () => _storage.Pages.UpdateProcessingStateAsync(Guid.NewGuid(), PageProcessingState.Completed, null, Ct));
    }
}
