using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Core.Text;
using Bindery.Pipeline.Export;
using Bindery.Pipeline.Processing;
using Bindery.Pipeline.Tests.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;

namespace Bindery.Pipeline.Tests.Export;

public sealed class BookExportServiceTests : IDisposable
{
    private static readonly DateTimeOffset _now = new(2026, 12, 27, 12, 0, 0, TimeSpan.Zero);

    private readonly DirectoryBookFileStore _files = new();
    private readonly FakePageImageService _images = new();
    private readonly RecordingEpubWriter _writer = new();
    private readonly Guid _coverPage = Guid.CreateVersion7();
    private readonly Book _book;

    public BookExportServiceTests()
    {
        _book = new Book(Guid.CreateVersion7(), "The Silver Lake: Part 1", "Anna Beispiel", "de", BookStatus.Scanning, null, _now, _now);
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

    private BookExportService Service(BookContent content)
    {
        return new BookExportService(
            new FixedBookContentService(content),
            _images,
            _writer,
            _files,
            new PageProcessingOptions(WorkDirectory),
            new FixedTimeProvider(_now),
            NullLogger<BookExportService>.Instance);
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
