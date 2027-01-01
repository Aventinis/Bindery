using Bindery.Core.Models;
using Bindery.Core.Ocr;
using Bindery.Pipeline.Tests.Infrastructure;
using Bindery.Pipeline.Text;

namespace Bindery.Pipeline.Tests.Text;

public sealed class BookTextServiceTests
{
    private readonly Guid _bookId = Guid.CreateVersion7();
    private readonly InMemoryPageTextRepository _texts = new();
    private readonly InMemoryPageLayoutRepository _layouts = new();
    private readonly InMemoryPagePictureRepository _pictures = new();
    private readonly RecordingPageLineExtractor _extractor = new();
    private readonly RecordingBookTextComposer _composer = new();

    [Fact]
    public async Task ComposeAsync_ComposesThePagesInReadingOrderFromTheirLayouts()
    {
        var first = NewPage();
        var second = NewPage();
        Recognized(first, "first text");
        Recognized(second, "second text");

        var text = await Service(first, second).ComposeAsync(_bookId, TestContext.Current.CancellationToken);

        Assert.Equal([first.Id, second.Id], _composer.Pages.Select(page => page.PageId));
        Assert.Equal(["layout", "layout"], text.Paragraphs.Select(paragraph => paragraph.Text));
    }

    [Fact]
    public async Task ComposeAsync_HandsEachPageItsPictures()
    {
        var recognized = NewPage();
        var edited = NewPage();
        var plain = NewPage();
        Recognized(recognized, "recognized");
        Recognized(edited, "recognized");
        Recognized(plain, "recognized");
        await _texts.SaveAsync(edited.Id, "edited by hand", PageTextSource.UserEdited, null, TestContext.Current.CancellationToken);
        var onRecognized = AddPicture(recognized);
        var onEdited = AddPicture(edited);

        await Service(recognized, edited, plain).ComposeAsync(_bookId, TestContext.Current.CancellationToken);

        Assert.Equal(onRecognized, Assert.Single(_extractor.Pictures[recognized.Id]));
        Assert.Equal(onEdited, Assert.Single(_extractor.Pictures[edited.Id]));
        Assert.False(_extractor.Pictures.ContainsKey(plain.Id));
    }

    [Fact]
    public async Task ComposeAsync_UsesTheTextTheUserEditedWithItsLayout()
    {
        var page = NewPage();
        Recognized(page, "recognized");
        await _texts.SaveAsync(page.Id, "edited by hand", PageTextSource.UserEdited, null, TestContext.Current.CancellationToken);

        var text = await Service(page).ComposeAsync(_bookId, TestContext.Current.CancellationToken);

        Assert.Equal("edited by hand + layout", Assert.Single(text.Paragraphs).Text);
    }

    [Fact]
    public async Task ComposeAsync_MarksOnlyPagesTheUserEditedAsChecked()
    {
        var edited = NewPage();
        var recognized = NewPage();
        var plain = NewPage();
        Recognized(edited, "recognized");
        Recognized(recognized, "recognized");
        await _texts.SaveAsync(edited.Id, "edited by hand", PageTextSource.UserEdited, null, TestContext.Current.CancellationToken);
        await _texts.SaveAsync(plain.Id, "recognized before layouts", PageTextSource.Ocr, 0.9, TestContext.Current.CancellationToken);

        await Service(edited, recognized, plain).ComposeAsync(_bookId, TestContext.Current.CancellationToken);

        Assert.Equal([true, false, false], _composer.Pages.Select(page => page.IsChecked));
    }

    [Fact]
    public async Task ComposeAsync_UsesTheTextTheUserEditedOnAPageWithoutLayout()
    {
        var page = NewPage();
        await _texts.SaveAsync(page.Id, "edited by hand", PageTextSource.UserEdited, null, TestContext.Current.CancellationToken);

        var text = await Service(page).ComposeAsync(_bookId, TestContext.Current.CancellationToken);

        Assert.Equal("edited by hand", Assert.Single(text.Paragraphs).Text);
    }

    [Fact]
    public async Task ComposeAsync_FallsBackToTheTextOfAPageWithoutLayout()
    {
        var page = NewPage();
        await _texts.SaveAsync(page.Id, "recognized before layouts", PageTextSource.Ocr, 0.9, TestContext.Current.CancellationToken);

        var text = await Service(page).ComposeAsync(_bookId, TestContext.Current.CancellationToken);

        Assert.Equal("recognized before layouts", Assert.Single(text.Paragraphs).Text);
    }

    [Theory]
    [InlineData(PageRole.Illustration)]
    [InlineData(PageRole.Contents)]
    [InlineData(PageRole.Skip)]
    public async Task ComposeAsync_LeavesOutPagesThatAreNotBookText(PageRole role)
    {
        var text = NewPage();
        var other = NewPage() with { Role = role };
        Recognized(text, "text");
        Recognized(other, "other");

        await Service(text, other).ComposeAsync(_bookId, TestContext.Current.CancellationToken);

        Assert.Equal([text.Id], _composer.Pages.Select(page => page.PageId));
    }

    [Fact]
    public async Task ComposeAsync_LeavesOutPagesThatAreNotRecognizedYet()
    {
        var done = NewPage();
        var pending = NewPage() with { ProcessingState = PageProcessingState.Pending };
        Recognized(done, "text");

        await Service(done, pending).ComposeAsync(_bookId, TestContext.Current.CancellationToken);

        Assert.Equal([done.Id], _composer.Pages.Select(page => page.PageId));
    }

    [Fact]
    public async Task ComposeAsync_StopsWhenCancelled()
    {
        var page = NewPage();
        Recognized(page, "text");
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Service(page).ComposeAsync(_bookId, cancellation.Token));
    }

    private BookTextService Service(params Page[] pages)
    {
        return new BookTextService(new FixedBookPageRepository(pages), _texts, _layouts, _pictures, _extractor, _composer);
    }

    private PagePicture AddPicture(Page page)
    {
        var picture = new PagePicture(Guid.CreateVersion7(), page.Id, new(0.1, 0.5, 0.8, 0.3), PictureSource.Suggested);
        _pictures.Pictures.Add(picture);

        return picture;
    }

    private Page NewPage()
    {
        return new Page(Guid.CreateVersion7(), _bookId, Guid.CreateVersion7(), PageSide.Single, PageProcessingState.Completed, null);
    }

    private void Recognized(Page page, string text)
    {
        _texts.Texts[page.Id] = new PageText(page.Id, text, PageTextSource.Ocr, 0.9, DateTimeOffset.UnixEpoch);
        _layouts.Layouts[page.Id] = OcrResult.Empty(800, 1200);
    }
}
