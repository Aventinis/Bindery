using Bindery.Core.Models;
using Bindery.Core.Ocr;
using Bindery.Core.Storage;
using Bindery.Core.Text;
using Bindery.Pipeline.Tests.Infrastructure;
using Bindery.Pipeline.Text;

namespace Bindery.Pipeline.Tests.Text;

public sealed class BookOutlineServiceTests
{
    private static readonly Guid _bookId = Guid.CreateVersion7();

    private readonly InMemoryBookRepository _books = new();
    private readonly InMemoryChapterRepository _chapters = new();
    private readonly InMemoryPageLayoutRepository _layouts = new();
    private readonly FixedContentsReader _contentsReader = new();
    private readonly RecordingContentsChapterMatcher _contentsMatcher = new();
    private readonly Page _first = Page(PageRole.Text);
    private readonly Page _second = Page(PageRole.Illustration);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task LoadAsync_StoresNewSuggestionsAndReturnsTextPagesAndChapters()
    {
        _books.Add(_bookId, "The Silver Lake");
        var text = new BookText([new TextParagraph(_first.Id, "Chapter 1", TextParagraphKind.Heading, true)], []);
        var suggestion = new ChapterSuggestion(_first.Id, 0, "Chapter 1");
        var suggester = new FixedChapterSuggester(suggestion);
        var service = Service(text, suggester);

        var outline = await service.LoadAsync(_bookId, Token);

        Assert.Same(text, outline.Text);
        Assert.Same(text, suggester.Text);
        Assert.Equal("The Silver Lake", suggester.BookTitle);
        Assert.Equal([suggestion with { Title = "Chapter 1 (checked)" }], Assert.Single(_chapters.SuggestionCalls));
        Assert.Equal([_first.Id, _second.Id], outline.PageOrder);
        Assert.Equal((_first.Id, "Chapter 1 (checked)", ChapterSource.Suggested), (Assert.Single(outline.Chapters).StartPageId, outline.Chapters[0].Title, outline.Chapters[0].Source));
    }

    [Fact]
    public async Task LoadAsync_ChecksTheSuggestionsAgainstTheContentsPages()
    {
        _books.Add(_bookId, "The Silver Lake");
        var contents = Page(PageRole.Contents);
        var otherContents = Page(PageRole.Contents);
        var withoutLayout = Page(PageRole.Contents);
        _layouts.Layouts[contents.Id] = OcrResult.Empty(800, 1200);
        _layouts.Layouts[otherContents.Id] = OcrResult.Empty(600, 1200);
        _layouts.Layouts[_first.Id] = OcrResult.Empty(700, 1200);
        var service = Service(BookText.Empty, new FixedChapterSuggester(), [contents, otherContents, withoutLayout, _first, _second]);

        await service.LoadAsync(_bookId, Token);

        Assert.Equal(["width 800", "width 600"], _contentsMatcher.Contents!.Select(entry => entry.Title));
        Assert.Equal(2, _contentsReader.LayoutsRead);
        Assert.Equal([contents.Id, otherContents.Id, withoutLayout.Id, _first.Id, _second.Id], _contentsMatcher.PageOrder);
    }

    [Fact]
    public async Task LoadAsync_ThrowsForUnknownBook()
    {
        var service = Service(BookText.Empty, new FixedChapterSuggester());

        await Assert.ThrowsAsync<EntityNotFoundException>(() => service.LoadAsync(_bookId, Token));
        Assert.Empty(_chapters.SuggestionCalls);
    }

    private BookOutlineService Service(BookText text, FixedChapterSuggester suggester, Page[]? pages = null)
    {
        return new BookOutlineService(
            _books,
            new FixedBookPageRepository(pages ?? [_first, _second]),
            _chapters,
            new FixedBookTextService(text),
            suggester,
            _layouts,
            _contentsReader,
            _contentsMatcher);
    }

    private static Page Page(PageRole role)
    {
        return new Page(Guid.CreateVersion7(), _bookId, Guid.CreateVersion7(), PageSide.Single, PageProcessingState.Completed, null, role);
    }
}
