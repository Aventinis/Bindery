using Bindery.Core.Models;
using Bindery.Core.Ocr;
using Bindery.Core.Text;
using Bindery.Pipeline.Tests.Infrastructure;
using Bindery.Pipeline.Text;

namespace Bindery.Pipeline.Tests.Text;

public sealed class WordSuggestionServiceTests
{
    private readonly Guid _bookId = Guid.CreateVersion7();
    private readonly InMemoryPageTextRepository _texts = new();
    private readonly InMemoryPageLayoutRepository _layouts = new();
    private readonly InMemoryWordDismissalRepository _dismissals = new();
    private readonly RecordingWordSuggester _suggester = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SuggestAsync_ChecksThePagesInReadingOrderFromTheirLayouts()
    {
        var first = NewPage();
        var second = NewPage();
        Recognized(first);
        Recognized(second);

        await Service(first, second).SuggestAsync(_bookId, Ct);

        Assert.Equal([first.Id, second.Id], _suggester.Pages.Select(page => page.PageId));
        Assert.All(_suggester.Pages, page => Assert.Equal("layout", Assert.Single(page.Words).Text));
        Assert.All(_suggester.Pages, page => Assert.False(page.IsChecked));
    }

    [Fact]
    public async Task SuggestAsync_CountsTheTextTheUserEditedAsChecked()
    {
        var page = NewPage();
        Recognized(page);
        await _texts.SaveAsync(page.Id, "edited", PageTextSource.UserEdited, null, Ct);

        await Service(page).SuggestAsync(_bookId, Ct);

        var words = Assert.Single(_suggester.Pages);
        Assert.True(words.IsChecked);
        Assert.Equal("edited", Assert.Single(words.Words).Text);
    }

    [Fact]
    public async Task SuggestAsync_ReadsThePlainTextOfAPageWithoutLayout()
    {
        var page = NewPage();
        await _texts.SaveAsync(page.Id, "recognized before layouts", PageTextSource.Ocr, 0.9, Ct);

        await Service(page).SuggestAsync(_bookId, Ct);

        var words = Assert.Single(_suggester.Pages);
        Assert.False(words.IsChecked);
        Assert.Equal("recognized before layouts", Assert.Single(words.Words).Text);
    }

    [Theory]
    [InlineData(PageRole.Illustration)]
    [InlineData(PageRole.Contents)]
    [InlineData(PageRole.Skip)]
    public async Task SuggestAsync_LeavesOutPagesThatAreNotBookText(PageRole role)
    {
        var text = NewPage();
        var other = NewPage() with { Role = role };
        Recognized(text);
        Recognized(other);

        await Service(text, other).SuggestAsync(_bookId, Ct);

        Assert.Equal([text.Id], _suggester.Pages.Select(page => page.PageId));
    }

    [Fact]
    public async Task SuggestAsync_LeavesOutPagesWithoutText()
    {
        var done = NewPage();
        var pending = NewPage() with { ProcessingState = PageProcessingState.Pending };
        Recognized(done);

        await Service(done, pending).SuggestAsync(_bookId, Ct);

        Assert.Equal([done.Id], _suggester.Pages.Select(page => page.PageId));
    }

    [Fact]
    public async Task SuggestAsync_PassesTheWordsTheUserKeptAndReturnsTheSuggestions()
    {
        var page = NewPage();
        Recognized(page);
        await _dismissals.AddAsync(_bookId, "Mutter", Ct);
        var expected = new PageWordSuggestions(page.Id, [new WordSuggestion("Madchen", "Mädchen")]);
        _suggester.Result = [expected];

        var result = await Service(page).SuggestAsync(_bookId, Ct);

        Assert.Equal(["Mutter"], _suggester.DismissedWords);
        Assert.Equal(expected, Assert.Single(result));
    }

    [Fact]
    public async Task SuggestAsync_StopsWhenCancelled()
    {
        var page = NewPage();
        Recognized(page);
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Service(page).SuggestAsync(_bookId, cancellation.Token));
    }

    [Fact]
    public async Task DismissAsync_KeepsTheWordForTheBook()
    {
        await Service().DismissAsync(_bookId, "Mutter", Ct);

        Assert.Equal(["Mutter"], _dismissals.Words[_bookId]);
    }

    private WordSuggestionService Service(params Page[] pages)
    {
        return new WordSuggestionService(
            new FixedBookPageRepository(pages),
            _texts,
            _layouts,
            _dismissals,
            new RecordingPageWordExtractor(),
            _suggester);
    }

    private Page NewPage()
    {
        return new Page(Guid.CreateVersion7(), _bookId, Guid.CreateVersion7(), PageSide.Single, PageProcessingState.Completed, null);
    }

    private void Recognized(Page page)
    {
        _texts.Texts[page.Id] = new PageText(page.Id, "recognized", PageTextSource.Ocr, 0.9, DateTimeOffset.UnixEpoch);
        _layouts.Layouts[page.Id] = OcrResult.Empty(800, 1200);
    }
}
