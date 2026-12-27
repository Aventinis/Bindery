using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Storage.Tests.Infrastructure;

namespace Bindery.Storage.Tests.Repositories;

public sealed class PageTextRepositoryTests : IDisposable
{
    private readonly TestStorage _storage = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _storage.Dispose();

    [Fact]
    public async Task SaveAsync_ThenGetAsync_ReturnsTheText()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);

        var saved = await _storage.Texts.SaveAsync(left.Id, "Es war einmal …", PageTextSource.Ocr, 0.87, Ct);

        Assert.Equal(saved, await _storage.Texts.GetAsync(left.Id, Ct));
        Assert.Equal(_storage.Clock.GetUtcNow(), saved.UpdatedAt);
    }

    [Fact]
    public async Task SaveAsync_ReplacesExistingText()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Texts.SaveAsync(left.Id, "Es war einrnal", PageTextSource.Ocr, 0.6, Ct);
        _storage.Clock.Advance(TimeSpan.FromMinutes(5));

        await _storage.Texts.SaveAsync(left.Id, "Es war einmal", PageTextSource.UserEdited, null, Ct);

        var stored = await _storage.Texts.GetAsync(left.Id, Ct);
        Assert.Equal("Es war einmal", stored?.Text);
        Assert.Equal(PageTextSource.UserEdited, stored?.Source);
        Assert.Null(stored?.Confidence);
        Assert.Equal(_storage.Clock.GetUtcNow(), stored?.UpdatedAt);
    }

    [Fact]
    public async Task SaveAsync_AcceptsEmptyTextForBlankPages()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);

        var saved = await _storage.Texts.SaveAsync(left.Id, string.Empty, PageTextSource.Ocr, 1.0, Ct);

        Assert.Equal(string.Empty, saved.Text);
    }

    [Fact]
    public async Task SaveAsync_ThrowsForUnknownPage()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(
            () => _storage.Texts.SaveAsync(Guid.NewGuid(), "text", PageTextSource.Ocr, null, Ct));
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(1.1)]
    public async Task SaveAsync_RejectsConfidenceOutsideZeroToOne(double confidence)
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => _storage.Texts.SaveAsync(left.Id, "text", PageTextSource.Ocr, confidence, Ct));
    }

    [Fact]
    public async Task GetAsync_ReturnsNullForPageWithoutText()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);

        Assert.Null(await _storage.Texts.GetAsync(left.Id, Ct));
    }

    [Fact]
    public async Task Text_IsDeletedWithItsPage()
    {
        var (_, capture, _, right) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Texts.SaveAsync(right.Id, "right page", PageTextSource.Ocr, null, Ct);

        await _storage.Pages.SetPagesForCaptureAsync(capture.Id, [PageSide.Left], Ct);

        Assert.Null(await _storage.Texts.GetAsync(right.Id, Ct));
    }

    [Fact]
    public async Task GetStatusesByBookAsync_ReturnsSourceAndConfidenceInReadingOrder()
    {
        var (book, _, left, right) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        using var image = TestData.Image();
        var second = await _storage.Captures.InsertAsync(book.Id, 0, CaptureMode.SinglePage, image, Ct);
        var single = (await _storage.Pages.SetPagesForCaptureAsync(second.Id, [PageSide.Single], Ct))[0];
        await _storage.Texts.SaveAsync(right.Id, "right", PageTextSource.UserEdited, 0.5, Ct);
        await _storage.Texts.SaveAsync(left.Id, "left", PageTextSource.Ocr, 0.9, Ct);
        await _storage.Texts.SaveAsync(single.Id, "single", PageTextSource.Ocr, null, Ct);

        var statuses = await _storage.Texts.GetStatusesByBookAsync(book.Id, Ct);

        Assert.Equal(
            [
                new PageTextStatus(single.Id, PageTextSource.Ocr, null),
                new PageTextStatus(left.Id, PageTextSource.Ocr, 0.9),
                new PageTextStatus(right.Id, PageTextSource.UserEdited, 0.5),
            ],
            statuses);
    }

    [Fact]
    public async Task GetStatusesByBookAsync_LeavesOutPagesWithoutTextAndOtherBooks()
    {
        var (book, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        var (_, _, otherLeft, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct, "Other book");
        await _storage.Texts.SaveAsync(left.Id, "left", PageTextSource.Ocr, 0.4, Ct);
        await _storage.Texts.SaveAsync(otherLeft.Id, "other", PageTextSource.Ocr, 0.4, Ct);

        var statuses = await _storage.Texts.GetStatusesByBookAsync(book.Id, Ct);

        var status = Assert.Single(statuses);
        Assert.Equal(left.Id, status.PageId);
        Assert.True(status.IsUncertain);
    }

    [Fact]
    public async Task GetStatusesByBookAsync_ReturnsEmptyForUnknownBook()
    {
        Assert.Empty(await _storage.Texts.GetStatusesByBookAsync(Guid.NewGuid(), Ct));
    }
}
