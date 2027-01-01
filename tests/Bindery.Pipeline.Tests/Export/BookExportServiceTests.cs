using Bindery.Core.Export;
using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Core.Text;
using Bindery.Pipeline.Export;
using Bindery.Pipeline.Pictures;
using Bindery.Pipeline.Processing;
using Bindery.Pipeline.Tests.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;

namespace Bindery.Pipeline.Tests.Export;

public sealed class BookExportServiceTests : IDisposable
{
    private static readonly DateTimeOffset _now = new(2026, 12, 27, 12, 0, 0, TimeSpan.Zero);

    private readonly DirectoryBookFileStore _files = new();
    private readonly FakePageImageService _images = new();
    private readonly InMemoryPagePictureRepository _pictures = new();
    private readonly FixedPictureSpreadFinder _spreads = new();
    private readonly RecordingEpubWriter _writer = new();
    private readonly InMemoryBookVersionRepository _versions = new();
    private IEbookRulesVersion[] _rules = [new FixedRulesVersion("epub", 1), new FixedRulesVersion("text", 1)];
    private readonly Guid _coverPage = Guid.CreateVersion7();
    private readonly Book _book;

    public BookExportServiceTests()
    {
        _book = new Book(Guid.CreateVersion7(), "The Silver Lake: Part 1", "Anna Beispiel", "de", BookStatus.Scanning, null, _now, _now);
        _versions.Add(_book.Id, contentVersion: 4);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private string WorkDirectory => Path.Combine(_files.Root, "work");

    public void Dispose()
    {
        _files.Dispose();
    }

    [Fact]
    public async Task ExportAsync_StoresTheEbookInTheBooksExportFolder()
    {
        var export = await Service(Content()).ExportAsync(_book.Id, Ct);

        Assert.Equal(_files.GetFilePath(_book.Id, BookFileKind.Export, _book.Id, ".epub"), export.FilePath);
        Assert.Equal(RecordingEpubWriter.Marker, await File.ReadAllTextAsync(export.FilePath, Ct));
        Assert.Equal("The Silver Lake Part 1.epub", export.FileName);
        Assert.Equal(1, export.ChapterCount);
        Assert.Equal(3, export.ParagraphCount);
        Assert.True(export.HasCover);
    }

    [Fact]
    public async Task ExportAsync_HandsTheBookAndItsSectionsToTheWriter()
    {
        var content = Content();

        await Service(content).ExportAsync(_book.Id, Ct);

        var document = _writer.Document!;
        Assert.Equal(_book.Id, document.Id);
        Assert.Equal(_book.Title, document.Title);
        Assert.Equal("Anna Beispiel", document.Author);
        Assert.Equal("de", document.Language);
        Assert.Equal(_now, document.Modified);
        Assert.Same(content.Sections, document.Sections);
    }

    [Fact]
    public async Task ExportAsync_RendersTheCoverPageInColour()
    {
        await Service(Content()).ExportAsync(_book.Id, Ct);

        Assert.Equal([_coverPage], _images.Pages);
        var options = Assert.Single(_images.Options);
        Assert.False(options?.Grayscale);
        Assert.Equal(1600, options?.MaxLongEdge);
        Assert.Equal(FakePageImageService.Image, _writer.Cover);
    }

    [Fact]
    public async Task ExportAsync_LeavesOutACoverThatCannotBeRendered()
    {
        _images.Fails = true;

        var export = await Service(Content()).ExportAsync(_book.Id, Ct);

        Assert.False(export.HasCover);
        Assert.Null(_writer.Document?.CoverImagePath);
    }

    [Fact]
    public async Task ExportAsync_RendersEachIllustrationPageInColourAndCountsIt()
    {
        var (content, map, drawing) = ContentWithIllustrations();

        var export = await Service(content).ExportAsync(_book.Id, Ct);

        Assert.Equal([_coverPage, map, drawing], _images.Pages);
        Assert.All(_images.Options, options => Assert.Equal(BookExportService.IllustrationOptions, options));
        Assert.Equal([map, drawing], _writer.Document!.Illustrations.Select(illustration => illustration.PageId));
        Assert.Equal(FakePageImageService.Image, _writer.Illustrations[map]);
        Assert.Equal(2, export.IllustrationCount);
        Assert.Equal(2, export.ParagraphCount);
        Assert.Empty(Directory.EnumerateFiles(WorkDirectory, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task ExportAsync_LeavesOutAnIllustrationThatCannotBeRendered()
    {
        var (content, map, drawing) = ContentWithIllustrations();
        _images.FailingPages.Add(map);

        var export = await Service(content).ExportAsync(_book.Id, Ct);

        Assert.Equal([drawing], _writer.Document!.Illustrations.Select(illustration => illustration.PageId));
        Assert.Equal(1, export.IllustrationCount);
        Assert.True(export.HasCover);
        Assert.Empty(Directory.EnumerateFiles(WorkDirectory, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task ExportAsync_CutsEachPictureWithinATextPageFromItsPage()
    {
        var page = Guid.CreateVersion7();
        var region = new PictureRegion(0.1, 0.4, 0.8, 0.3);
        var picture = new PagePicture(Guid.CreateVersion7(), page, region, PictureSource.Suggested);
        _pictures.Pictures.Add(picture);

        var export = await Service(ContentWithPicture(page, picture.Id)).ExportAsync(_book.Id, Ct);

        Assert.Equal([_coverPage, page], _images.Pages);
        Assert.Equal(BookExportService.IllustrationOptions with { Region = region }, _images.Options[1]);
        var illustration = Assert.Single(_writer.Document!.Illustrations);
        Assert.Equal(picture.Id, illustration.PictureId);
        Assert.Equal(page, illustration.PageId);
        Assert.Equal(FakePageImageService.Image, _writer.Illustrations[picture.Id]);
        Assert.Equal(1, export.IllustrationCount);
        Assert.Equal(2, export.ParagraphCount);
        Assert.Empty(Directory.EnumerateFiles(WorkDirectory, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task ExportAsync_JoinsAPictureAcrossADoublePageOnce()
    {
        var (left, right) = AddSpread();

        var export = await Service(ContentWithPicture(left.PageId, left.Id)).ExportAsync(_book.Id, Ct);

        var (joinedLeft, joinedRight, options) = Assert.Single(_images.Spreads);
        Assert.Equal((left, right), (joinedLeft, joinedRight));
        Assert.Equal(BookExportService.IllustrationOptions, options);
        Assert.Equal([_coverPage], _images.Pages);
        var illustration = Assert.Single(_writer.Document!.Illustrations);
        Assert.Equal(left.Id, illustration.PictureId);
        Assert.Equal(1, export.IllustrationCount);
        Assert.Empty(Directory.EnumerateFiles(WorkDirectory, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task ExportAsync_ShowsTheLeftHalfAloneWhenJoiningFails()
    {
        var (left, _) = AddSpread();
        _images.SpreadsFail = true;

        var export = await Service(ContentWithPicture(left.PageId, left.Id)).ExportAsync(_book.Id, Ct);

        Assert.Single(_images.Spreads);
        Assert.Equal([_coverPage, left.PageId], _images.Pages);
        Assert.Equal(BookExportService.IllustrationOptions with { Region = left.Region }, _images.Options[1]);
        Assert.Equal(left.Id, Assert.Single(_writer.Document!.Illustrations).PictureId);
        Assert.Equal(1, export.IllustrationCount);
    }

    [Fact]
    public async Task ExportAsync_JoinsAPictureAcrossADoublePageOnItsLeftIllustrationPage()
    {
        var (left, right) = AddSpread();

        var export = await Service(ContentWithIllustrationPage(left.PageId)).ExportAsync(_book.Id, Ct);

        var (joinedLeft, joinedRight, _) = Assert.Single(_images.Spreads);
        Assert.Equal((left, right), (joinedLeft, joinedRight));
        Assert.Equal([_coverPage], _images.Pages);
        var illustration = Assert.Single(_writer.Document!.Illustrations);
        Assert.Equal(left.PageId, illustration.PageId);
        Assert.Null(illustration.PictureId);
        Assert.Equal(1, export.IllustrationCount);
    }

    [Fact]
    public async Task ExportAsync_ShowsTheWholeIllustrationPageWhenJoiningFails()
    {
        var (left, _) = AddSpread();
        _images.SpreadsFail = true;

        var export = await Service(ContentWithIllustrationPage(left.PageId)).ExportAsync(_book.Id, Ct);

        Assert.Single(_images.Spreads);
        Assert.Equal([_coverPage, left.PageId], _images.Pages);
        Assert.Equal(BookExportService.IllustrationOptions, _images.Options[1]);
        Assert.Equal(1, export.IllustrationCount);
    }

    [Fact]
    public async Task ExportAsync_LeavesOutAPictureThatIsNoLongerStored()
    {
        var page = Guid.CreateVersion7();

        var export = await Service(ContentWithPicture(page, Guid.CreateVersion7())).ExportAsync(_book.Id, Ct);

        Assert.Equal([_coverPage], _images.Pages);
        Assert.Empty(_writer.Document!.Illustrations);
        Assert.Equal(0, export.IllustrationCount);
    }

    [Fact]
    public async Task ExportAsync_ExportsABookWithoutPagesWithoutCover()
    {
        var export = await Service(new BookContent(_book, null, [])).ExportAsync(_book.Id, Ct);

        Assert.False(export.HasCover);
        Assert.Equal(0, export.ParagraphCount);
        Assert.Empty(_images.Pages);
    }

    [Fact]
    public async Task ExportAsync_LeavesNoTemporaryFilesBehind()
    {
        await Service(Content()).ExportAsync(_book.Id, Ct);

        Assert.Empty(Directory.EnumerateFiles(WorkDirectory, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task ExportAsync_KeepsThePreviousEbookWhenWritingFails()
    {
        var previous = await Service(Content()).ExportAsync(_book.Id, Ct);
        await File.WriteAllTextAsync(previous.FilePath, "previous", Ct);
        _writer.Fails = true;

        await Assert.ThrowsAsync<IOException>(() => Service(Content()).ExportAsync(_book.Id, Ct));

        Assert.Equal("previous", await File.ReadAllTextAsync(previous.FilePath, Ct));
        Assert.Empty(Directory.EnumerateFiles(WorkDirectory, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task GetStateAsync_IsNoneWithoutAnEbook()
    {
        Assert.Equal(EbookState.None, await Service(Content()).GetStateAsync(_book.Id, Ct));
    }

    [Fact]
    public async Task ExportAsync_MakesTheEbookCurrent()
    {
        var service = Service(Content());

        await service.ExportAsync(_book.Id, Ct);

        Assert.Equal(4, (await _versions.GetAsync(_book.Id, Ct))!.ExportedVersion);
        Assert.Equal(EbookState.Current, await service.GetStateAsync(_book.Id, Ct));
    }

    [Fact]
    public async Task GetStateAsync_IsOutdatedAfterAChange()
    {
        var service = Service(Content());
        await service.ExportAsync(_book.Id, Ct);

        _versions.Change(_book.Id);

        Assert.Equal(EbookState.Outdated, await service.GetStateAsync(_book.Id, Ct));
    }

    [Fact]
    public async Task GetStateAsync_IsOutdatedWhenItIsUnknownWhatTheEbookWasMadeFrom()
    {
        // An e-book made before the app recorded exports.
        using var old = new MemoryStream([1]);
        await _files.WriteFileAsync(_book.Id, BookFileKind.Export, _book.Id, ".epub", old, Ct);

        Assert.Equal(EbookState.Outdated, await Service(Content()).GetStateAsync(_book.Id, Ct));
    }

    [Fact]
    public async Task ExportAsync_ChangeWhileExportingLeavesTheEbookOutdated()
    {
        var contents = new FixedBookContentService(Content()) { Composing = () => _versions.Change(_book.Id) };
        var service = Service(contents);

        await service.ExportAsync(_book.Id, Ct);

        Assert.Equal(4, (await _versions.GetAsync(_book.Id, Ct))!.ExportedVersion);
        Assert.Equal(EbookState.Outdated, await service.GetStateAsync(_book.Id, Ct));
    }

    [Fact]
    public async Task ExportAsync_FailedExportKeepsTheRecordedVersion()
    {
        var service = Service(Content());
        await service.ExportAsync(_book.Id, Ct);
        _versions.Change(_book.Id);
        _writer.Fails = true;

        await Assert.ThrowsAsync<IOException>(() => service.ExportAsync(_book.Id, Ct));

        Assert.Equal(4, (await _versions.GetAsync(_book.Id, Ct))!.ExportedVersion);
    }

    [Fact]
    public async Task ExportAsync_StoresTheRulesTheEbookWasMadeWith()
    {
        await Service(Content()).ExportAsync(_book.Id, Ct);

        Assert.Equal("epub:1;text:1", (await _versions.GetAsync(_book.Id, Ct))!.ExportedRules);
    }

    [Fact]
    public async Task GetStateAsync_IsImprovableAfterAnUpdateWithNewerRules()
    {
        await Service(Content()).ExportAsync(_book.Id, Ct);

        _rules = [new FixedRulesVersion("epub", 1), new FixedRulesVersion("text", 2)];

        Assert.Equal(EbookState.Improvable, await Service(Content()).GetStateAsync(_book.Id, Ct));
    }

    [Fact]
    public async Task GetStateAsync_IsImprovableWhenANewRuleSetJoins()
    {
        await Service(Content()).ExportAsync(_book.Id, Ct);

        _rules = [.. _rules, new FixedRulesVersion("layout", 1)];

        Assert.Equal(EbookState.Improvable, await Service(Content()).GetStateAsync(_book.Id, Ct));
    }

    [Fact]
    public async Task GetStateAsync_AChangeToTheBookOutweighsNewerRules()
    {
        await Service(Content()).ExportAsync(_book.Id, Ct);
        _versions.Change(_book.Id);

        _rules = [new FixedRulesVersion("epub", 2), new FixedRulesVersion("text", 1)];

        Assert.Equal(EbookState.Outdated, await Service(Content()).GetStateAsync(_book.Id, Ct));
    }

    [Fact]
    public async Task GetStateAsync_IsImprovableWhenTheRulesAreUnknown()
    {
        using var old = new MemoryStream([1]);
        await _files.WriteFileAsync(_book.Id, BookFileKind.Export, _book.Id, ".epub", old, Ct);
        _versions.Add(_book.Id, contentVersion: 4, exportedVersion: 4);

        Assert.Equal(EbookState.Improvable, await Service(Content()).GetStateAsync(_book.Id, Ct));
    }

    [Fact]
    public async Task ExportAsync_MakesAnImprovableEbookCurrent()
    {
        await Service(Content()).ExportAsync(_book.Id, Ct);
        _rules = [new FixedRulesVersion("epub", 2), new FixedRulesVersion("text", 1)];
        var updated = Service(Content());

        await updated.ExportAsync(_book.Id, Ct);

        Assert.Equal(EbookState.Current, await updated.GetStateAsync(_book.Id, Ct));
    }

    [Fact]
    public async Task ExportAsync_ThrowsForAnUnknownBook()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Service(Content()).ExportAsync(Guid.CreateVersion7(), Ct));
    }

    private BookExportService Service(BookContent content)
    {
        return Service(new FixedBookContentService(content));
    }

    private BookExportService Service(FixedBookContentService contents)
    {
        return new BookExportService(
            contents,
            _images,
            _pictures,
            _spreads,
            _writer,
            _files,
            _versions,
            _rules,
            new PageProcessingOptions(WorkDirectory),
            new FixedTimeProvider(_now),
            NullLogger<BookExportService>.Instance);
    }

    /// <summary>A chapter with a map and a drawing page between its paragraphs; the map is placed twice by mistake.</summary>
    private (BookContent Content, Guid Map, Guid Drawing) ContentWithIllustrations()
    {
        var page = Guid.CreateVersion7();
        var map = Guid.CreateVersion7();
        var drawing = Guid.CreateVersion7();
        ChapterText[] sections =
        [
            new(
                Guid.CreateVersion7(),
                "Chapter 1",
                [
                    new TextParagraph(page, "The boat drifted.", TextParagraphKind.Paragraph),
                    new TextParagraph(map, string.Empty, TextParagraphKind.Illustration),
                    new TextParagraph(map, string.Empty, TextParagraphKind.Illustration),
                    new TextParagraph(drawing, string.Empty, TextParagraphKind.Illustration),
                    new TextParagraph(page, "Anna waited.", TextParagraphKind.Paragraph),
                ]),
        ];

        return (new BookContent(_book, _coverPage, sections), map, drawing);
    }

    /// <summary>A chapter with a picture between two paragraphs of the same page.</summary>
    /// <summary>Stores a picture across a double page and lets the finder report it.</summary>
    private (PagePicture Left, PagePicture Right) AddSpread()
    {
        var left = new PagePicture(Guid.CreateVersion7(), Guid.CreateVersion7(), new PictureRegion(0.2, 0.5, 0.75, 0.4), PictureSource.Suggested);
        var right = new PagePicture(Guid.CreateVersion7(), Guid.CreateVersion7(), new PictureRegion(0.05, 0.5, 0.8, 0.4), PictureSource.Suggested);
        _pictures.Pictures.Add(left);
        _pictures.Pictures.Add(right);
        _spreads.Spreads.Add(new PictureSpread(left, right));

        return (left, right);
    }

    private BookContent ContentWithIllustrationPage(Guid page)
    {
        ChapterText[] sections =
        [
            new(
                Guid.CreateVersion7(),
                "Chapter 1",
                [
                    new TextParagraph(Guid.CreateVersion7(), "The boat drifted.", TextParagraphKind.Paragraph),
                    new TextParagraph(page, string.Empty, TextParagraphKind.Illustration, StartsPage: true),
                ]),
        ];

        return new BookContent(_book, _coverPage, sections);
    }

    private BookContent ContentWithPicture(Guid page, Guid pictureId)
    {
        ChapterText[] sections =
        [
            new(
                Guid.CreateVersion7(),
                "Chapter 1",
                [
                    new TextParagraph(page, "The boat drifted.", TextParagraphKind.Paragraph),
                    new TextParagraph(page, string.Empty, TextParagraphKind.Illustration, PictureId: pictureId),
                    new TextParagraph(page, "Anna waited.", TextParagraphKind.Paragraph),
                ]),
        ];

        return new BookContent(_book, _coverPage, sections);
    }

    private BookContent Content()
    {
        var page = Guid.CreateVersion7();
        ChapterText[] sections =
        [
            new(null, null, [new TextParagraph(page, "Title page", TextParagraphKind.Heading)]),
            new(
                Guid.CreateVersion7(),
                "Chapter 1",
                [new TextParagraph(page, "Chapter 1", TextParagraphKind.Heading), new TextParagraph(page, "Text.", TextParagraphKind.Paragraph)]),
        ];

        return new BookContent(_book, _coverPage, sections);
    }
}
