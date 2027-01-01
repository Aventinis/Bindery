using Bindery.Core.Export;
using Bindery.Core.Reading;
using Bindery.Core.Storage;
using Bindery.Pipeline.Reading;
using Bindery.Pipeline.Tests.Infrastructure;

namespace Bindery.Pipeline.Tests.Reading;

public sealed class ReaderServiceTests : IDisposable
{
    private static readonly EpubOutline _outline = new(
        "Book",
        "de",
        [
            new EpubSectionInfo(0, "OEBPS/cover.xhtml", null, 0, 0, 0, 0),
            new EpubSectionInfo(1, "OEBPS/section-001.xhtml", "Book", 0, 10, 0, 500),
            new EpubSectionInfo(2, "OEBPS/section-002.xhtml", "Chapter 1", 10, 30, 500, 1500),
        ],
        [new TocEntry("Book", 1), new TocEntry("Chapter 1", 2)]);

    private readonly DirectoryBookFileStore _files = new();
    private readonly InMemoryBookRepository _books = new();
    private readonly InMemoryReadingPositionRepository _positions = new();
    private readonly RecordingBookExportService _exports;
    private readonly FixedEpubReader _epubs = new(_outline);
    private readonly ReaderService _service;
    private readonly Guid _bookId = Guid.CreateVersion7();

    public ReaderServiceTests()
    {
        _exports = new RecordingBookExportService(_files);
        _service = new ReaderService(_books, _files, _exports, _epubs, _positions);
        _books.Add(_bookId);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private string EbookPath => _files.GetFilePath(_bookId, BookFileKind.Export, _bookId, ".epub");

    public void Dispose()
    {
        _files.Dispose();
    }

    [Theory]
    [InlineData(EbookState.Outdated)]
    [InlineData(EbookState.Improvable)]
    public async Task OpenAsync_OpensAnEbookThatCouldBeMadeAgainAsItIsAndMarksIt(EbookState state)
    {
        await _exports.ExportAsync(_bookId, Ct);
        _exports.StoredState = state;

        var book = await _service.OpenAsync(_bookId, Ct);

        Assert.Equal(state, book.Ebook);
        Assert.Equal(1, _exports.Exports);
    }

    [Fact]
    public async Task OpenAsync_CurrentEbookIsNotMarked()
    {
        await _exports.ExportAsync(_bookId, Ct);

        var book = await _service.OpenAsync(_bookId, Ct);

        Assert.Equal(EbookState.Current, book.Ebook);
    }

    [Fact]
    public async Task OpenAsync_OpensTheExportedEbookAtTheStart()
    {
        await _exports.ExportAsync(_bookId, Ct);

        var book = await _service.OpenAsync(_bookId, Ct);

        Assert.Equal(1, _exports.Exports);
        Assert.Equal(EbookPath, book.FilePath);
        Assert.Equal([EbookPath], _epubs.ReadFiles);
        Assert.Same(_outline, book.Outline);
        Assert.Equal(ReadingPosition.Start(_bookId), book.Position);
    }

    [Fact]
    public async Task OpenAsync_CreatesTheEbookIfItWasNeverExported()
    {
        var book = await _service.OpenAsync(_bookId, Ct);

        Assert.Equal(1, _exports.Exports);
        Assert.Equal(EbookPath, book.FilePath);
    }

    [Fact]
    public async Task OpenAsync_ContinuesAtTheStoredPosition()
    {
        var stored = new ReadingPosition(_bookId, 25, 40, 0.6);
        await _service.SavePositionAsync(stored, Ct);

        var book = await _service.OpenAsync(_bookId, Ct);

        Assert.Equal(stored, book.Position);
    }

    [Fact]
    public async Task OpenAsync_MovesAPositionPastTheEndToTheLastParagraph()
    {
        await _positions.SetAsync(new ReadingPosition(_bookId, 55, 12, 0.98), Ct);

        var book = await _service.OpenAsync(_bookId, Ct);

        Assert.Equal(new ReadingPosition(_bookId, 39, 0, 0.98), book.Position);
    }

    [Fact]
    public async Task OpenAsync_FailsForAnUnknownBookWithoutExporting()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(() => _service.OpenAsync(Guid.CreateVersion7(), Ct));
        Assert.Equal(0, _exports.Exports);
    }

    [Fact]
    public async Task RecreateAsync_ExportsAgainAndKeepsThePosition()
    {
        await _exports.ExportAsync(_bookId, Ct);
        var stored = new ReadingPosition(_bookId, 12, 0, 0.3);
        await _service.SavePositionAsync(stored, Ct);

        var book = await _service.RecreateAsync(_bookId, Ct);

        Assert.Equal(2, _exports.Exports);
        Assert.Equal(stored, book.Position);
    }

    [Fact]
    public void EpubOutline_FindsTheSectionOfAParagraph()
    {
        Assert.Equal(1, _outline.SectionOf(0));
        Assert.Equal(1, _outline.SectionOf(9));
        Assert.Equal(2, _outline.SectionOf(10));
        Assert.Equal(2, _outline.SectionOf(500));
        Assert.Equal(40, _outline.ParagraphCount);
        Assert.Equal(2000, _outline.CharacterCount);
    }
}
