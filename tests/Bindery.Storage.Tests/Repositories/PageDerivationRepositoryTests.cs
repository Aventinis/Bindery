using Bindery.Core.Models;
using Bindery.Core.Ocr;
using Bindery.Core.Text;
using Bindery.Storage.Tests.Infrastructure;

namespace Bindery.Storage.Tests.Repositories;

public sealed class PageDerivationRepositoryTests : IDisposable
{
    private readonly TestStorage _storage = new();

    private static readonly OcrResult _layout = TestData.Layout("Recognized");

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _storage.Dispose();

    [Fact]
    public async Task GetOutdatedAsync_ReturnsCompletedPagesWithAnOlderVersionInReadingOrder()
    {
        var (book, _, left, right) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await CompleteAllAsync(version: 1);

        var outdated = await _storage.Derivations.GetOutdatedAsync(2, 10, Ct);

        Assert.Equal([left.Id, right.Id], outdated.Select(page => page.PageId));
        Assert.All(outdated, page => Assert.Equal(book.Id, page.BookId));
    }

    [Fact]
    public async Task GetOutdatedAsync_SkipsPagesDerivedWithTheCurrentVersion()
    {
        await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await CompleteAllAsync(version: 2);

        Assert.Empty(await _storage.Derivations.GetOutdatedAsync(2, 10, Ct));
    }

    [Fact]
    public async Task GetOutdatedAsync_SkipsPagesThatAreNotRecognizedYet()
    {
        await TestData.CreateBookWithPagesAsync(_storage, Ct);

        Assert.Empty(await _storage.Derivations.GetOutdatedAsync(2, 10, Ct));
    }

    [Fact]
    public async Task GetOutdatedAsync_ReturnsAtMostTheLimit()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await CompleteAllAsync(version: 1);

        var outdated = await _storage.Derivations.GetOutdatedAsync(2, 1, Ct);

        Assert.Equal(left.Id, Assert.Single(outdated).PageId);
    }

    [Fact]
    public async Task UpdateAsync_ReplacesTheRecognizedTextTheSuggestedRoleAndTheVersion()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await CompleteAllAsync(version: 1);

        var updated = await _storage.Derivations.UpdateAsync(left.Id, new DerivedPage("Derived again", 0.6, PageRole.Contents), 2, Ct);

        Assert.True(updated);
        var text = await _storage.Texts.GetAsync(left.Id, Ct);
        Assert.Equal("Derived again", text?.Text);
        Assert.Equal(0.6, text?.Confidence);
        Assert.Equal(PageTextSource.Ocr, text?.Source);
        Assert.Equal(PageRole.Contents, (await _storage.Pages.GetAsync(left.Id, Ct))?.Role);
        Assert.DoesNotContain(left.Id, (await _storage.Derivations.GetOutdatedAsync(2, 10, Ct)).Select(page => page.PageId));
    }

    [Fact]
    public async Task UpdateAsync_KeepsTextTheUserEditedButUpdatesTheSuggestedRole()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await CompleteAllAsync(version: 1);
        await _storage.Texts.SaveAsync(left.Id, "Corrected by hand", PageTextSource.UserEdited, 0.8, Ct);

        await _storage.Derivations.UpdateAsync(left.Id, new DerivedPage("Derived again", 0.6, PageRole.Illustration), 2, Ct);

        var text = await _storage.Texts.GetAsync(left.Id, Ct);
        Assert.Equal("Corrected by hand", text?.Text);
        Assert.Equal(PageTextSource.UserEdited, text?.Source);
        Assert.Equal(0.8, text?.Confidence);
        Assert.Equal(PageRole.Illustration, (await _storage.Pages.GetAsync(left.Id, Ct))?.Role);
    }

    [Fact]
    public async Task UpdateAsync_KeepsTheRoleTheUserChoseButReplacesTheText()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await CompleteAllAsync(version: 1);
        await _storage.Pages.SetRoleAsync(left.Id, PageRole.Skip, Ct);

        await _storage.Derivations.UpdateAsync(left.Id, new DerivedPage("Derived again", 0.6, PageRole.Contents), 2, Ct);

        var page = await _storage.Pages.GetAsync(left.Id, Ct);
        Assert.Equal(PageRole.Skip, page?.Role);
        Assert.Equal(PageRoleSource.User, page?.RoleSource);
        Assert.Equal("Derived again", (await _storage.Texts.GetAsync(left.Id, Ct))?.Text);
    }

    [Fact]
    public async Task UpdateAsync_KeepsTheTimeOfAnUnchangedText()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await CompleteAllAsync(version: 1);
        var before = await _storage.Texts.GetAsync(left.Id, Ct);
        _storage.Clock.Advance(TimeSpan.FromHours(1));

        await _storage.Derivations.UpdateAsync(left.Id, new DerivedPage(before!.Text, before.Confidence, PageRole.Text), 2, Ct);

        Assert.Equal(before.UpdatedAt, (await _storage.Texts.GetAsync(left.Id, Ct))?.UpdatedAt);
    }

    [Fact]
    public async Task UpdateAsync_DoesNothingForAPageAlreadyDerivedWithThatVersion()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await CompleteAllAsync(version: 2);

        var updated = await _storage.Derivations.UpdateAsync(left.Id, new DerivedPage("Older rules", 0.6, PageRole.Contents), 2, Ct);

        Assert.False(updated);
        Assert.Equal("Recognized", (await _storage.Texts.GetAsync(left.Id, Ct))?.Text);
        Assert.Equal(PageRole.Text, (await _storage.Pages.GetAsync(left.Id, Ct))?.Role);
    }

    [Fact]
    public async Task UpdateAsync_DoesNothingForAPageThatIsRecognizedAgain()
    {
        var (_, capture, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await CompleteAllAsync(version: 1);

        // E.g. the split line changed: the page is pending again.
        await _storage.Pages.SetPagesForCaptureAsync(capture.Id, [PageSide.Left, PageSide.Right], Ct);

        Assert.False(await _storage.Derivations.UpdateAsync(left.Id, new DerivedPage("Derived", 0.6, PageRole.Text), 2, Ct));
    }

    [Fact]
    public async Task UpdateAsync_ReturnsFalseForADeletedPage()
    {
        var (_, capture, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await CompleteAllAsync(version: 1);
        await _storage.Captures.DeleteAsync(capture.Id, Ct);

        Assert.False(await _storage.Derivations.UpdateAsync(left.Id, new DerivedPage("Derived", 0.6, PageRole.Text), 2, Ct));
    }

    [Fact]
    public async Task UpdateAsync_RejectsAConfidenceOutsideZeroToOne()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await CompleteAllAsync(version: 1);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => _storage.Derivations.UpdateAsync(left.Id, new DerivedPage("Derived", 1.5, PageRole.Text), 2, Ct));
    }

    [Fact]
    public async Task MarkAsync_RecordsTheVersionAndKeepsTextAndRole()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await CompleteAllAsync(version: 1);

        await _storage.Derivations.MarkAsync(left.Id, 2, Ct);

        Assert.DoesNotContain(left.Id, (await _storage.Derivations.GetOutdatedAsync(2, 10, Ct)).Select(page => page.PageId));
        Assert.Equal("Recognized", (await _storage.Texts.GetAsync(left.Id, Ct))?.Text);
        Assert.Equal(PageRole.Text, (await _storage.Pages.GetAsync(left.Id, Ct))?.Role);
    }

    private async Task CompleteAllAsync(int version)
    {
        while (await _storage.Processing.ClaimNextAsync(null, Ct) is { } page)
        {
            await _storage.Processing.CompleteAsync(
                page.Id,
                TestData.Recognition("Recognized", 0.9, _layout, derivationVersion: version),
                Ct);
        }
    }
}
