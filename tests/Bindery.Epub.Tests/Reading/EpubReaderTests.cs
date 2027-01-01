using System.IO.Compression;
using Bindery.Core.Export;
using Bindery.Core.Text;
using Bindery.Epub.Reading;
using Bindery.Epub.Tests.Writing;
using Bindery.Epub.Writing;

namespace Bindery.Epub.Tests.Reading;

public sealed class EpubReaderTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("bindery-epub-read-").FullName;
    private readonly EpubWriter _writer = new();
    private readonly EpubReader _reader = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public async Task ReadOutlineAsync_ListsTheSectionsInReadingOrderWithTheCoverFirst()
    {
        var path = await WriteAsync(SampleBooks.WithChapters(SampleBooks.WriteCover(_directory)));

        var outline = await _reader.ReadOutlineAsync(path, Ct);

        Assert.Equal("The Silver Lake & Other Stories", outline.Title);
        Assert.Equal("en", outline.Language);
        Assert.Equal(
            ["OEBPS/cover.xhtml", "OEBPS/section-001.xhtml", "OEBPS/section-002.xhtml", "OEBPS/section-003.xhtml"],
            outline.Sections.Select(section => section.EntryName));
        Assert.Equal([0, 1, 2, 3], outline.Sections.Select(section => section.Index));
    }

    [Fact]
    public async Task ReadOutlineAsync_CountsParagraphsAndHeadingsPerSection()
    {
        var path = await WriteAsync(SampleBooks.WithChapters(SampleBooks.WriteCover(_directory)));

        var outline = await _reader.ReadOutlineAsync(path, Ct);

        Assert.Equal([0, 2, 4, 2], outline.Sections.Select(section => section.ParagraphCount));
        Assert.Equal([0, 0, 2, 6], outline.Sections.Select(section => section.FirstParagraph));
        Assert.Equal(8, outline.ParagraphCount);
    }

    [Fact]
    public async Task ReadOutlineAsync_DoesNotCountPicturesAsParagraphs()
    {
        var path = await WriteAsync(SampleBooks.WithIllustrations(SampleBooks.WriteCover(_directory)));

        var outline = await _reader.ReadOutlineAsync(path, Ct);

        Assert.Equal(4, outline.ParagraphCount);
        Assert.Equal(4, Assert.Single(outline.Sections).ParagraphCount);
    }

    [Fact]
    public async Task ReadOutlineAsync_CountsTheCharactersOfTheText()
    {
        var document = SampleBooks.WithChapters(null);
        var path = await WriteAsync(document);

        var outline = await _reader.ReadOutlineAsync(path, Ct);

        var expected = document.Sections.Select(section => section.Paragraphs.Sum(paragraph => paragraph.Text.Length)).ToList();
        Assert.Equal(expected, outline.Sections.Select(section => section.CharacterCount));
        Assert.Equal(expected.Sum(), outline.CharacterCount);
        Assert.Equal([0L, expected[0], expected[0] + expected[1]], outline.Sections.Select(section => section.CharactersBefore));
    }

    [Fact]
    public async Task ReadOutlineAsync_ReadsTheTableOfContents()
    {
        var path = await WriteAsync(SampleBooks.WithChapters(SampleBooks.WriteCover(_directory)));

        var outline = await _reader.ReadOutlineAsync(path, Ct);

        Assert.Equal(
            ["The Silver Lake & Other Stories", "Chapter One – The Boat", "Kapitel 2: Über den See"],
            outline.Contents.Select(entry => entry.Label));
        Assert.Equal([1, 2, 3], outline.Contents.Select(entry => entry.SectionIndex));
        Assert.All(outline.Contents, entry => Assert.Equal(0, entry.Depth));
        Assert.Equal([null, "The Silver Lake & Other Stories", "Chapter One – The Boat", "Kapitel 2: Über den See"], outline.Sections.Select(section => section.Label));
    }

    [Fact]
    public async Task ReadOutlineAsync_ReadsHowDeepEachEntryIsNested()
    {
        var path = await WriteAsync(SampleBooks.WithParts());

        var outline = await _reader.ReadOutlineAsync(path, Ct);

        Assert.Equal(
            ["The Long Winter", "Prologue", "Part One", "Chapter 1", "Chapter 2", "Part Two", "Chapter 3", "Part Three"],
            outline.Contents.Select(entry => entry.Label));
        Assert.Equal([0, 0, 0, 1, 1, 0, 1, 0], outline.Contents.Select(entry => entry.Depth));
        Assert.Equal([0, 1, 2, 3, 4, 5, 6, 7], outline.Contents.Select(entry => entry.SectionIndex));
    }

    [Fact]
    public async Task ReadOutlineAsync_ReadsABookWithoutText()
    {
        var path = await WriteAsync(SampleBooks.Empty());

        var outline = await _reader.ReadOutlineAsync(path, Ct);

        var section = Assert.Single(outline.Sections);
        Assert.Equal(1, section.ParagraphCount);
        Assert.Equal("Empty book".Length, section.CharacterCount);
    }

    [Fact]
    public async Task ReadOutlineAsync_HandlesAThousandChapters()
    {
        var page = Guid.CreateVersion7();
        var sections = Enumerable.Range(1, 1000)
            .Select(number => new ChapterText(Guid.CreateVersion7(), $"Chapter {number}", [SampleBooks.Heading(page, $"Chapter {number}"), SampleBooks.Body(page, "Text.")]))
            .ToList();
        var path = await WriteAsync(SampleBooks.Plain() with { Sections = sections });

        var outline = await _reader.ReadOutlineAsync(path, Ct);

        Assert.Equal(1000, outline.Sections.Count);
        Assert.Equal(1000, outline.Contents.Count);
        Assert.Equal(2000, outline.ParagraphCount);
        Assert.Equal(1998, outline.Sections[^1].FirstParagraph);
    }

    [Fact]
    public async Task ReadOutlineAsync_RejectsAFileThatIsNoEbook()
    {
        var path = Path.Combine(_directory, "broken.epub");
        await File.WriteAllTextAsync(path, "not a zip", Ct);

        await Assert.ThrowsAsync<InvalidDataException>(() => _reader.ReadOutlineAsync(path, Ct));
    }

    [Fact]
    public async Task ReadOutlineAsync_RejectsAnArchiveWithoutContainer()
    {
        var path = Path.Combine(_directory, "empty.epub");
        using (var archive = ZipFile.Open(path, ZipArchiveMode.Create))
        {
            archive.CreateEntry("mimetype");
        }

        await Assert.ThrowsAsync<InvalidDataException>(() => _reader.ReadOutlineAsync(path, Ct));
    }

    [Fact]
    public async Task ReadEntryAsync_ReturnsTheBytesOfAFile()
    {
        var cover = SampleBooks.WriteCover(_directory);
        var path = await WriteAsync(SampleBooks.WithChapters(cover));

        var bytes = await _reader.ReadEntryAsync(path, "OEBPS/cover.jpg", Ct);

        Assert.Equal(await File.ReadAllBytesAsync(cover, Ct), bytes);
    }

    [Fact]
    public async Task ReadEntryAsync_ReturnsNothingForAMissingFile()
    {
        var path = await WriteAsync(SampleBooks.Plain());

        Assert.Null(await _reader.ReadEntryAsync(path, "OEBPS/missing.xhtml", Ct));
    }

    [Theory]
    [InlineData("OEBPS/content.opf", "section-001.xhtml", "OEBPS/section-001.xhtml")]
    [InlineData("OEBPS/nav.xhtml", "section-001.xhtml#start", "OEBPS/section-001.xhtml")]
    [InlineData("OEBPS/text/nav.xhtml", "../cover.xhtml", "OEBPS/cover.xhtml")]
    [InlineData("content.opf", "./a%20b.xhtml", "a b.xhtml")]
    public void Resolve_CombinesRelativeLinks(string baseEntry, string href, string expected)
    {
        Assert.Equal(expected, Bindery.Epub.Reading.EpubArchive.Resolve(baseEntry, href));
    }

    private async Task<string> WriteAsync(EpubDocument document)
    {
        var path = Path.Combine(_directory, $"{Guid.NewGuid():N}.epub");
        await using (var stream = File.Create(path))
        {
            await _writer.WriteAsync(document, stream, Ct);
        }

        return path;
    }
}
