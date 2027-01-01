using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Core.Text;
using Bindery.Pipeline.Pictures;
using Bindery.Pipeline.Tests.Infrastructure;
using Bindery.Pipeline.Text;

namespace Bindery.Pipeline.Tests.Text;

public sealed class BookContentServiceTests
{
    private static readonly Guid _bookId = Guid.CreateVersion7();
    private static readonly Guid _firstPage = Guid.CreateVersion7();
    private static readonly Guid _secondPage = Guid.CreateVersion7();

    private readonly InMemoryBookRepository _books = new();
    private readonly RecordingChapterDivider _divider = new();
    private readonly RecordingTypesetter _typesetter = new();
    private readonly List<Page> _pages = [];
    private readonly FixedPictureSpreadFinder _spreads = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ComposeAsync_DividesTheOutlineIntoChapters()
    {
        var book = _books.Add(_bookId, "The Silver Lake");
        var chapter = new Chapter(Guid.CreateVersion7(), _bookId, "One", _secondPage, 0, ChapterSource.User);
        var outline = new BookOutline(BookText.Empty, [_firstPage, _secondPage], [chapter]);

        var content = await Service(outline).ComposeAsync(_bookId, Token);

        Assert.Equal(book, content.Book);
        Assert.Equal([_firstPage, _secondPage], _divider.PageOrder);
        Assert.Equal([chapter], _divider.Chapters);
        Assert.Equal([chapter.Id], content.Sections.Select(section => section.ChapterId));
    }

    [Fact]
    public async Task ComposeAsync_TypesetsTheSectionsInTheBookLanguage()
    {
        _books.Add(_bookId, language: "en-GB");
        var chapter = new Chapter(Guid.CreateVersion7(), _bookId, "One", _firstPage, 0, ChapterSource.User);
        var outline = new BookOutline(BookText.Empty, [_firstPage], [chapter]);

        var content = await Service(outline).ComposeAsync(_bookId, Token);

        Assert.Equal("en-GB", _typesetter.Language);
        Assert.Equal(["One"], _typesetter.Sections!.Select(section => section.Title));
        Assert.Equal(["typeset One"], content.Sections.Select(section => section.Title));
    }

    [Fact]
    public async Task ComposeAsync_UsesTheChosenCover()
    {
        _books.Add(_bookId, coverPageId: _secondPage);

        var content = await Service(new BookOutline(BookText.Empty, [_firstPage, _secondPage], [])).ComposeAsync(_bookId, Token);

        Assert.Equal(_secondPage, content.CoverPageId);
    }

    [Fact]
    public async Task ComposeAsync_UsesTheFirstPageAsCoverIfNoneWasChosen()
    {
        _books.Add(_bookId);

        var content = await Service(new BookOutline(BookText.Empty, [_firstPage, _secondPage], [])).ComposeAsync(_bookId, Token);

        Assert.Equal(_firstPage, content.CoverPageId);
    }

    [Fact]
    public async Task ComposeAsync_HasNoCoverWithoutPages()
    {
        _books.Add(_bookId);

        var content = await Service(new BookOutline(BookText.Empty, [], [])).ComposeAsync(_bookId, Token);

        Assert.Null(content.CoverPageId);
        Assert.Empty(content.Sections);
    }

    [Fact]
    public async Task ComposeAsync_PlacesIllustrationPagesInTheTextBeforeDividingIt()
    {
        _books.Add(_bookId);
        var map = Guid.CreateVersion7();
        var contents = Guid.CreateVersion7();
        _pages.Add(PageWith(_firstPage, PageRole.Text));
        _pages.Add(PageWith(map, PageRole.Illustration));
        _pages.Add(PageWith(contents, PageRole.Contents));
        _pages.Add(PageWith(_secondPage, PageRole.Text));
        var text = new BookText(
            [
                new TextParagraph(_firstPage, "The boat drifted.", TextParagraphKind.Paragraph),
                new TextParagraph(_secondPage, "Anna waited.", TextParagraphKind.Paragraph),
            ],
            []);

        await Service(new BookOutline(text, [_firstPage, map, contents, _secondPage], [])).ComposeAsync(_bookId, Token);

        Assert.Equal(
            [TextParagraphKind.Paragraph, TextParagraphKind.Illustration, TextParagraphKind.Paragraph],
            _divider.Text!.Paragraphs.Select(paragraph => paragraph.Kind));
        Assert.Equal(map, _divider.Text.Paragraphs[1].PageId);
    }

    [Fact]
    public async Task ComposeAsync_PlacesThePicturesWithinTextPagesBeforeDividingTheText()
    {
        _books.Add(_bookId);
        var picture = Guid.CreateVersion7();
        var text = new BookText(
            [
                new TextParagraph(_firstPage, "The boat drifted.", TextParagraphKind.Paragraph),
                new TextParagraph(_firstPage, "Anna waited.", TextParagraphKind.Paragraph),
            ],
            [])
        {
            Pictures = [new BookPicture(picture, _firstPage, 1)],
        };

        await Service(new BookOutline(text, [_firstPage], [])).ComposeAsync(_bookId, Token);

        var placed = _divider.Text!.Paragraphs;
        Assert.Equal([TextParagraphKind.Paragraph, TextParagraphKind.Illustration, TextParagraphKind.Paragraph], placed.Select(paragraph => paragraph.Kind));
        Assert.Equal(picture, placed[1].PictureId);
        Assert.Equal(_firstPage, placed[1].PageId);
        Assert.Empty(_divider.Text.Pictures);
    }

    [Fact]
    public async Task ComposeAsync_PlacesAPictureAcrossADoublePageOnce()
    {
        _books.Add(_bookId);
        var left = new PagePicture(Guid.CreateVersion7(), _firstPage, new PictureRegion(0.2, 0.5, 0.75, 0.4), PictureSource.Suggested);
        var right = new PagePicture(Guid.CreateVersion7(), _secondPage, new PictureRegion(0.05, 0.5, 0.8, 0.4), PictureSource.Suggested);
        _spreads.Spreads.Add(new PictureSpread(left, right));
        var text = new BookText(
            [
                new TextParagraph(_firstPage, "The boat drifted.", TextParagraphKind.Paragraph),
                new TextParagraph(_secondPage, "Anna waited.", TextParagraphKind.Paragraph),
            ],
            [])
        {
            Pictures = [new BookPicture(left.Id, _firstPage, 1), new BookPicture(right.Id, _secondPage, 2)],
        };

        await Service(new BookOutline(text, [_firstPage, _secondPage], [])).ComposeAsync(_bookId, Token);

        var pictures = _divider.Text!.Paragraphs.Where(paragraph => paragraph.PictureId is not null);
        Assert.Equal([left.Id], pictures.Select(paragraph => paragraph.PictureId));
    }

    [Fact]
    public async Task ComposeAsync_ShowsAPictureAcrossTwoIllustrationPagesOnce()
    {
        _books.Add(_bookId);
        _pages.Add(PageWith(_firstPage, PageRole.Illustration));
        _pages.Add(PageWith(_secondPage, PageRole.Illustration));
        var left = new PagePicture(Guid.CreateVersion7(), _firstPage, new PictureRegion(0.05, 0.05, 0.9, 0.9), PictureSource.Suggested);
        var right = new PagePicture(Guid.CreateVersion7(), _secondPage, new PictureRegion(0.05, 0.05, 0.9, 0.9), PictureSource.Suggested);
        _spreads.Spreads.Add(new PictureSpread(left, right));

        await Service(new BookOutline(BookText.Empty, [_firstPage, _secondPage], [])).ComposeAsync(_bookId, Token);

        var illustration = Assert.Single(_divider.Text!.Paragraphs);
        Assert.Equal(TextParagraphKind.Illustration, illustration.Kind);
        Assert.Equal(_firstPage, illustration.PageId);
        Assert.Null(illustration.PictureId);
    }

    [Fact]
    public async Task ComposeAsync_ThrowsForUnknownBook()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(
            () => Service(new BookOutline(BookText.Empty, [], [])).ComposeAsync(_bookId, Token));
    }

    private BookContentService Service(BookOutline outline)
    {
        return new BookContentService(_books, new FixedBookPageRepository(_pages), new FixedBookOutlineService(outline), _divider, _typesetter, _spreads);
    }

    private static Page PageWith(Guid id, PageRole role)
    {
        return new Page(id, _bookId, Guid.CreateVersion7(), PageSide.Single, PageProcessingState.Completed, null, role);
    }
}
