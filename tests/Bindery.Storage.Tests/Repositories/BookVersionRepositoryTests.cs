using Bindery.Core.Models;
using Bindery.Core.Splitting;
using Bindery.Core.Storage;
using Bindery.Core.Text;
using Bindery.Storage.Tests.Infrastructure;

namespace Bindery.Storage.Tests.Repositories;

/// <summary>
/// The content version rises with every change that ends up in the e-book, whichever repository makes it, and stays
/// with changes that do not.
/// </summary>
public sealed class BookVersionRepositoryTests : IDisposable
{
    private readonly TestStorage _storage = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _storage.Dispose();

    [Fact]
    public async Task GetAsync_NewBookWasNeverExported()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);

        var versions = await _storage.Versions.GetAsync(book.Id, Ct);

        Assert.Equal(new BookVersions(0, null), versions);
        Assert.False(versions!.IsExportCurrent);
    }

    [Fact]
    public async Task GetAsync_ReturnsNullForUnknownBook()
    {
        Assert.Null(await _storage.Versions.GetAsync(Guid.NewGuid(), Ct));
    }

    [Fact]
    public async Task MarkExportedAsync_MakesTheExportCurrentUntilTheNextChange()
    {
        var (book, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        var version = await VersionOfAsync(book.Id);

        await _storage.Versions.MarkExportedAsync(book.Id, version, "epub:2;text:1", Ct);

        var marked = await _storage.Versions.GetAsync(book.Id, Ct);
        Assert.True(marked!.IsExportCurrent);
        Assert.Equal("epub:2;text:1", marked.ExportedRules);

        await _storage.Texts.SaveAsync(left.Id, "Edited", PageTextSource.UserEdited, null, Ct);

        var after = await _storage.Versions.GetAsync(book.Id, Ct);
        Assert.False(after!.IsExportCurrent);
        Assert.Equal(version, after.ExportedVersion);
    }

    [Fact]
    public async Task MarkExportedAsync_ThrowsForUnknownBook()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(() => _storage.Versions.MarkExportedAsync(Guid.NewGuid(), 1, "text:1", Ct));
    }

    [Fact]
    public async Task Metadata_RaisesTheVersion()
    {
        var (book, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);

        await AssertRaisesAsync(book.Id, () => _storage.Books.UpdateAsync(book with { Title = "New title" }, Ct));

        var renamed = (await _storage.Books.GetAsync(book.Id, Ct))!;
        await AssertRaisesAsync(book.Id, () => _storage.Books.UpdateAsync(renamed with { Author = "Anna" }, Ct));

        var withAuthor = (await _storage.Books.GetAsync(book.Id, Ct))!;
        await AssertRaisesAsync(book.Id, () => _storage.Books.UpdateAsync(withAuthor with { Language = "de" }, Ct));

        var withLanguage = (await _storage.Books.GetAsync(book.Id, Ct))!;
        await AssertRaisesAsync(book.Id, () => _storage.Books.UpdateAsync(withLanguage with { CoverPageId = left.Id }, Ct));
    }

    [Fact]
    public async Task SavingUnchangedMetadata_KeepsTheVersion()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);

        await AssertKeepsAsync(book.Id, () => _storage.Books.UpdateAsync(book, Ct));
    }

    [Fact]
    public async Task Captures_RaiseTheVersion()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);
        var captures = await TestData.AppendCapturesAsync(_storage, book.Id, 2, Ct);

        await AssertRaisesAsync(book.Id, () => TestData.AppendCapturesAsync(_storage, book.Id, 1, Ct));
        await AssertRaisesAsync(book.Id, () => _storage.Captures.MoveAsync(captures[1].Id, 0, Ct));
        await AssertRaisesAsync(book.Id, () => _storage.Captures.SetModeAsync(captures[0].Id, CaptureMode.SinglePage, Ct));
        await AssertRaisesAsync(book.Id, () => _storage.Captures.DeleteAsync(captures[0].Id, Ct));
    }

    [Fact]
    public async Task SplitLine_RaisesTheVersionOnlyWhenItMoves()
    {
        var (book, capture, _, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        var split = new CaptureSplit(capture.Id, 0.5, SplitSource.Detected, 0.7);

        await AssertRaisesAsync(book.Id, () => _storage.Splits.SetAsync(split, Ct));
        await AssertKeepsAsync(book.Id, () => _storage.Splits.SetAsync(split, Ct));
        await AssertRaisesAsync(book.Id, () => _storage.Splits.SetAsync(split with { SplitX = 0.45, Source = SplitSource.Manual }, Ct));
    }

    [Fact]
    public async Task PagesAndRoles_RaiseTheVersion()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);
        var captures = await TestData.AppendCapturesAsync(_storage, book.Id, 1, Ct);
        IReadOnlyList<Page> pages = [];

        await AssertRaisesAsync(book.Id, async () => pages = await _storage.Pages.SetPagesForCaptureAsync(captures[0].Id, [PageSide.Left, PageSide.Right], Ct));
        await AssertRaisesAsync(book.Id, () => _storage.Pages.SetRoleAsync(pages[0].Id, PageRole.Contents, Ct));
        await AssertKeepsAsync(book.Id, () => _storage.Pages.SetRoleAsync(pages[0].Id, PageRole.Contents, Ct));
        await AssertRaisesAsync(book.Id, () => _storage.Pages.SetPagesForCaptureAsync(captures[0].Id, [PageSide.Single], Ct));
    }

    [Fact]
    public async Task EditedText_RaisesTheVersion()
    {
        var (book, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Texts.SaveAsync(left.Id, "Recognized", PageTextSource.Ocr, 0.9, Ct);

        await AssertRaisesAsync(book.Id, () => _storage.Texts.SaveAsync(left.Id, "Corrected", PageTextSource.UserEdited, 0.9, Ct));
        await AssertKeepsAsync(book.Id, () => _storage.Texts.SaveAsync(left.Id, "Corrected", PageTextSource.UserEdited, 0.5, Ct));
    }

    [Fact]
    public async Task CompletedRecognition_RaisesTheVersion()
    {
        var (book, _, _, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        var page = await _storage.Processing.ClaimNextAsync(null, Ct);

        await AssertRaisesAsync(
            book.Id,
            () => _storage.Processing.CompleteAsync(page!.Id, TestData.Recognition("Text", 0.9, TestData.Layout("Text")), Ct));
    }

    [Fact]
    public async Task ProcessingState_KeepsTheVersion()
    {
        var (book, _, _, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);

        await AssertKeepsAsync(book.Id, async () =>
        {
            var page = await _storage.Processing.ClaimNextAsync(null, Ct);
            await _storage.Processing.FailAsync(page!.Id, "failed", Ct);
            await _storage.Processing.RetryFailedAsync(book.Id, Ct);
        });
    }

    [Fact]
    public async Task DerivationWithTheSameText_KeepsTheVersion()
    {
        var (book, _, _, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        var page = await _storage.Processing.ClaimNextAsync(null, Ct);
        await _storage.Processing.CompleteAsync(page!.Id, TestData.Recognition("Text", 0.9, TestData.Layout("Text")), Ct);

        await AssertKeepsAsync(book.Id, () => _storage.Derivations.UpdateAsync(page.Id, new DerivedPage("Text", 0.8, PageRole.Text), 2, Ct));
        await AssertRaisesAsync(book.Id, () => _storage.Derivations.UpdateAsync(page.Id, new DerivedPage("Other text", 0.8, PageRole.Text), 3, Ct));
    }

    [Fact]
    public async Task UsersChapters_RaiseTheVersion()
    {
        var (book, _, left, right) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        Chapter chapter = null!;

        await AssertRaisesAsync(book.Id, async () => chapter = await _storage.Chapters.AddAsync(left.Id, 0, "One", cancellationToken: Ct));
        await AssertRaisesAsync(book.Id, () => _storage.Chapters.RenameAsync(chapter.Id, "First", Ct));
        await AssertRaisesAsync(book.Id, () => _storage.Chapters.DeleteAsync(chapter.Id, Ct));
    }

    [Fact]
    public async Task ChangingTheLevelOfAChapter_RaisesTheVersionOnlyWhenItChanges()
    {
        var (book, _, left, right) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        var chapter = await _storage.Chapters.AddAsync(left.Id, 0, "One", cancellationToken: Ct);
        await _storage.Chapters.ReplaceSuggestionsAsync(book.Id, [new(right.Id, 0, "Part Two", ChapterLevel.Part)], Ct);
        var suggestion = (await _storage.Chapters.GetByBookAsync(book.Id, Ct)).Single(stored => stored.Source == ChapterSource.Suggested);

        await AssertRaisesAsync(book.Id, () => _storage.Chapters.SetLevelAsync(chapter.Id, ChapterLevel.Part, Ct));
        await AssertKeepsAsync(book.Id, () => _storage.Chapters.SetLevelAsync(chapter.Id, ChapterLevel.Part, Ct));
        await AssertRaisesAsync(book.Id, () => _storage.Chapters.SetLevelAsync(suggestion.Id, ChapterLevel.Part, Ct));
    }

    [Fact]
    public async Task DeletingASuggestion_RaisesTheVersionThroughItsDismissal()
    {
        var (book, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Chapters.ReplaceSuggestionsAsync(book.Id, [new(left.Id, 0, "Suggested")], Ct);
        var suggestion = (await _storage.Chapters.GetByBookAsync(book.Id, Ct)).Single();

        await AssertRaisesAsync(book.Id, () => _storage.Chapters.DeleteAsync(suggestion.Id, Ct));
    }

    [Fact]
    public async Task ReplacingSuggestions_KeepsTheVersion()
    {
        var (book, _, left, right) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Chapters.ReplaceSuggestionsAsync(book.Id, [new(left.Id, 0, "Suggested")], Ct);

        await AssertKeepsAsync(book.Id, () => _storage.Chapters.ReplaceSuggestionsAsync(book.Id, [new(right.Id, 1, "Other")], Ct));
    }

    [Fact]
    public async Task ReadingAndWordDecisions_KeepTheVersion()
    {
        var (book, _, _, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);

        await AssertKeepsAsync(book.Id, async () =>
        {
            await _storage.ReadingPositions.SetAsync(new Core.Reading.ReadingPosition(book.Id, 3, 0, 0.5), Ct);
            await _storage.WordDismissals.AddAsync(book.Id, "Anna", Ct);
        });
    }

    [Fact]
    public async Task VersionsOfOtherBooks_StayAsTheyAre()
    {
        var (first, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct, "First");
        var (second, _, _, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct, "Second");

        await AssertKeepsAsync(second.Id, () => _storage.Texts.SaveAsync(left.Id, "Text", PageTextSource.UserEdited, null, Ct));
        Assert.True(await VersionOfAsync(first.Id) > 0);
    }

    private async Task AssertRaisesAsync(Guid bookId, Func<Task> change)
    {
        var before = await VersionOfAsync(bookId);

        await change();

        Assert.True(await VersionOfAsync(bookId) > before, "The content version did not rise.");
    }

    private async Task AssertKeepsAsync(Guid bookId, Func<Task> change)
    {
        var before = await VersionOfAsync(bookId);

        await change();

        Assert.Equal(before, await VersionOfAsync(bookId));
    }

    private async Task<long> VersionOfAsync(Guid bookId)
    {
        return (await _storage.Versions.GetAsync(bookId, Ct))!.ContentVersion;
    }
}
