using Bindery.Core.Models;
using Bindery.Pipeline.Capturing;
using Bindery.Pipeline.Tests.Infrastructure;

namespace Bindery.Pipeline.Tests.Capturing;

public sealed class PageDecisionTransferTests
{
    private static readonly Guid _bookId = Guid.CreateVersion7();

    private readonly InMemoryPageRepository _pages = new();
    private readonly InMemoryChapterRepository _chapters = new();
    private readonly InMemoryBookRepository _books = new();
    private readonly PageDecisionTransfer _transfer;

    public PageDecisionTransferTests()
    {
        _transfer = new PageDecisionTransfer(_pages, _chapters, _books);
        _books.Add(_bookId);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Transfer_MovesTheUsersChaptersCoverAndRolesToTheSameSides()
    {
        var (old, oldPages) = await CaptureAsync(PageSide.Left, PageSide.Right);
        await _pages.SetRoleAsync(oldPages[1].Id, PageRole.Illustration, Token);
        await _books.UpdateAsync((await _books.GetAsync(_bookId, Token))! with { CoverPageId = oldPages[1].Id }, Token);
        await _chapters.AddAsync(oldPages[1].Id, 2, "Chapter 3", cancellationToken: Token);
        var (replacement, newPages) = await CaptureAsync(PageSide.Left, PageSide.Right);

        var decisions = await _transfer.ReadAsync(old, Token);
        await _transfer.ApplyAsync(decisions, replacement.Id, Token);

        var right = (await _pages.GetAsync(newPages[1].Id, Token))!;
        Assert.Equal((PageRole.Illustration, PageRoleSource.User), (right.Role, right.RoleSource));
        Assert.Equal(PageRoleSource.Suggested, (await _pages.GetAsync(newPages[0].Id, Token))!.RoleSource);
        Assert.Equal(newPages[1].Id, (await _books.GetAsync(_bookId, Token))!.CoverPageId);
        Assert.Contains(_chapters.Chapters, chapter => chapter.StartPageId == newPages[1].Id && chapter.StartParagraph == 2 && chapter.Title == "Chapter 3");
    }

    [Fact]
    public async Task Transfer_KeepsThePartOfTheUser()
    {
        var (old, oldPages) = await CaptureAsync(PageSide.Left, PageSide.Right);
        await _chapters.AddAsync(oldPages[0].Id, 0, "Part Two", ChapterLevel.Part, Token);
        var (replacement, newPages) = await CaptureAsync(PageSide.Left, PageSide.Right);

        await _transfer.ApplyAsync(await _transfer.ReadAsync(old, Token), replacement.Id, Token);

        var part = Assert.Single(_chapters.Chapters, chapter => chapter.StartPageId == newPages[0].Id);
        Assert.Equal(ChapterLevel.Part, part.Level);
    }

    [Fact]
    public async Task Transfer_MovesDecisionsToTheFirstPageWhenTheSideIsGone()
    {
        var (old, oldPages) = await CaptureAsync(PageSide.Single);
        await _chapters.AddAsync(oldPages[0].Id, 0, "Prologue", cancellationToken: Token);
        var (replacement, newPages) = await CaptureAsync(PageSide.Left, PageSide.Right);

        await _transfer.ApplyAsync(await _transfer.ReadAsync(old, Token), replacement.Id, Token);

        Assert.Contains(_chapters.Chapters, chapter => chapter.StartPageId == newPages[0].Id && chapter.Title == "Prologue");
    }

    [Fact]
    public async Task Transfer_KeepsTheFirstChapterWhenTwoPagesFoldIntoOne()
    {
        var (old, oldPages) = await CaptureAsync(PageSide.Left, PageSide.Right);
        await _pages.SetRoleAsync(oldPages[0].Id, PageRole.Contents, Token);
        await _pages.SetRoleAsync(oldPages[1].Id, PageRole.Skip, Token);
        await _chapters.AddAsync(oldPages[0].Id, 0, "Left", cancellationToken: Token);
        await _chapters.AddAsync(oldPages[1].Id, 0, "Right", cancellationToken: Token);
        var (replacement, newPages) = await CaptureAsync(PageSide.Single);

        await _transfer.ApplyAsync(await _transfer.ReadAsync(old, Token), replacement.Id, Token);

        Assert.Equal(["Left"], _chapters.Chapters.Where(chapter => chapter.StartPageId == newPages[0].Id).Select(chapter => chapter.Title));
        Assert.Equal(PageRole.Contents, (await _pages.GetAsync(newPages[0].Id, Token))!.Role);
    }

    [Fact]
    public async Task Transfer_LeavesSuggestionsBehind()
    {
        var (old, oldPages) = await CaptureAsync(PageSide.Single);
        await _chapters.ReplaceSuggestionsAsync(_bookId, [new(oldPages[0].Id, 0, "Suggested")], Token);
        var (replacement, newPages) = await CaptureAsync(PageSide.Single);

        var decisions = await _transfer.ReadAsync(old, Token);
        await _transfer.ApplyAsync(decisions, replacement.Id, Token);

        Assert.True(decisions.IsEmpty);
        Assert.DoesNotContain(_chapters.Chapters, chapter => chapter.StartPageId == newPages[0].Id);
    }

    [Fact]
    public async Task Transfer_DoesNothingWhenTheNewCaptureHasNoPagesYet()
    {
        var (old, oldPages) = await CaptureAsync(PageSide.Single);
        await _chapters.AddAsync(oldPages[0].Id, 0, "One", cancellationToken: Token);

        await _transfer.ApplyAsync(await _transfer.ReadAsync(old, Token), Guid.CreateVersion7(), Token);

        Assert.Single(_chapters.Chapters);
    }

    [Fact]
    public async Task ReadAsync_ReturnsNothingForACaptureWithoutPages()
    {
        var capture = new ScanCapture(Guid.CreateVersion7(), _bookId, 0, CaptureMode.DoublePage, DateTimeOffset.UnixEpoch);

        Assert.True((await _transfer.ReadAsync(capture, Token)).IsEmpty);
    }

    private async Task<(ScanCapture Capture, IReadOnlyList<Page> Pages)> CaptureAsync(params PageSide[] sides)
    {
        var mode = sides.Contains(PageSide.Single) ? CaptureMode.SinglePage : CaptureMode.DoublePage;
        var capture = new ScanCapture(Guid.CreateVersion7(), _bookId, 0, mode, DateTimeOffset.UnixEpoch);
        var pages = await _pages.SetPagesForCaptureAsync(capture.Id, sides, Token);

        return (capture, pages);
    }
}
