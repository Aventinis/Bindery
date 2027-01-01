using System.Buffers.Binary;
using System.Text;
using System.Xml.Linq;
using Bindery.Core.Export;
using Bindery.Core.Text;
using Bindery.Epub.Writing;

namespace Bindery.Epub.Tests.Writing;

public sealed class EpubWriterTests : IDisposable
{
    private static readonly XNamespace _opf = "http://www.idpf.org/2007/opf";
    private static readonly XNamespace _dc = "http://purl.org/dc/elements/1.1/";
    private static readonly XNamespace _xhtml = "http://www.w3.org/1999/xhtml";
    private static readonly XNamespace _ops = "http://www.idpf.org/2007/ops";

    private readonly string _directory = Directory.CreateTempSubdirectory("bindery-epub-").FullName;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public async Task Write_StartsWithTheMimeTypeStoredWithoutCompressionOrExtraField()
    {
        var bytes = await WriteAsync(SampleBooks.Plain());

        // Local file header: signature, flags at 6, method at 8, name length at 26, extra length at 28, name at 30.
        Assert.Equal(0x04034b50u, BinaryPrimitives.ReadUInt32LittleEndian(bytes));
        Assert.Equal(0, BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(6)) & 0x08);
        Assert.Equal(0, BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(8)));
        Assert.Equal(8, BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(26)));
        Assert.Equal(0, BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(28)));
        Assert.Equal("mimetypeapplication/epub+zip", Encoding.ASCII.GetString(bytes, 30, 28));
    }

    [Fact]
    public async Task Write_AddsTheContainerPackageNavigationStylesheetCoverAndSections()
    {
        using var epub = await WriteArchiveAsync(SampleBooks.WithChapters(SampleBooks.WriteCover(_directory)));

        Assert.Equal(
            [
                "mimetype", "META-INF/container.xml", "OEBPS/content.opf", "OEBPS/nav.xhtml", "OEBPS/style.css",
                "OEBPS/cover.jpg", "OEBPS/cover.xhtml", "OEBPS/section-001.xhtml", "OEBPS/section-002.xhtml",
                "OEBPS/section-003.xhtml",
            ],
            epub.Names);
        var rootFile = epub.Xml("META-INF/container.xml").Descendants().Single(element => element.Name.LocalName == "rootfile");
        Assert.Equal("OEBPS/content.opf", rootFile.Attribute("full-path")?.Value);
    }

    [Fact]
    public async Task Write_DescribesTheBookInThePackage()
    {
        using var epub = await WriteArchiveAsync(SampleBooks.WithChapters(SampleBooks.WriteCover(_directory)));

        var package = epub.Xml("OEBPS/content.opf");
        var metadata = package.Root!.Element(_opf + "metadata")!;
        Assert.Equal("3.0", package.Root.Attribute("version")?.Value);
        Assert.Equal("urn:uuid:0184dd00-0000-7000-8000-000000000001", metadata.Element(_dc + "identifier")?.Value);
        Assert.Equal("The Silver Lake & Other Stories", metadata.Element(_dc + "title")?.Value);
        Assert.Equal("Anna Beispiel", metadata.Element(_dc + "creator")?.Value);
        Assert.Equal("en", metadata.Element(_dc + "language")?.Value);
        Assert.Equal("2026-12-27T09:30:15Z", Meta(metadata, "property", "dcterms:modified")?.Value);
        Assert.Equal("cover-image", Meta(metadata, "name", "cover")?.Attribute("content")?.Value);
    }

    [Fact]
    public async Task Write_ListsTheFilesAndReadsTheCoverFirst()
    {
        using var epub = await WriteArchiveAsync(SampleBooks.WithChapters(SampleBooks.WriteCover(_directory)));

        var package = epub.Xml("OEBPS/content.opf").Root!;
        var items = package.Element(_opf + "manifest")!.Elements(_opf + "item").ToList();
        var spine = package.Element(_opf + "spine")!.Elements(_opf + "itemref").Select(item => item.Attribute("idref")?.Value);
        Assert.Equal("nav", Item(items, "nav.xhtml").Attribute("properties")?.Value);
        Assert.Equal("cover-image", Item(items, "cover.jpg").Attribute("properties")?.Value);
        Assert.Equal("image/jpeg", Item(items, "cover.jpg").Attribute("media-type")?.Value);
        Assert.Equal(["cover", "section-001", "section-002", "section-003"], spine);
        Assert.All(items, item => Assert.Contains("OEBPS/" + item.Attribute("href")?.Value, epub.Names));
        Assert.Equal(Convert.FromBase64String(SampleBooks.CoverJpegBase64), epub.Data("OEBPS/cover.jpg"));
    }

    [Fact]
    public async Task Write_NamesChaptersInTheTableOfContentsAndTheTextBeforeThemByTheBookTitle()
    {
        using var epub = await WriteArchiveAsync(SampleBooks.WithChapters(coverImagePath: null));

        var entries = epub.Xml("OEBPS/nav.xhtml").Descendants(_xhtml + "a").ToList();
        Assert.Equal(["The Silver Lake & Other Stories", "Chapter One – The Boat", "Kapitel 2: Über den See"], entries.Select(entry => entry.Value));
        Assert.Equal(["section-001.xhtml", "section-002.xhtml", "section-003.xhtml"], entries.Select(entry => entry.Attribute("href")?.Value));
        Assert.Equal("toc", epub.Xml("OEBPS/nav.xhtml").Descendants(_xhtml + "nav").Single().Attribute(_ops + "type")?.Value);
    }

    [Fact]
    public async Task Write_ListsTheChaptersOfAPartBelowIt()
    {
        using var epub = await WriteArchiveAsync(SampleBooks.WithParts());

        var list = epub.Xml("OEBPS/nav.xhtml").Descendants(_xhtml + "nav").Single().Element(_xhtml + "ol")!;
        var top = list.Elements(_xhtml + "li").ToList();

        Assert.Equal(["The Long Winter", "Prologue", "Part One", "Part Two", "Part Three"], top.Select(Label));
        Assert.Equal(["Chapter 1", "Chapter 2"], Nested(top[2]));
        Assert.Equal(["Chapter 3"], Nested(top[3]));
        Assert.Null(top[0].Element(_xhtml + "ol"));
        Assert.Null(top[1].Element(_xhtml + "ol"));
        Assert.Null(top[4].Element(_xhtml + "ol"));
    }

    [Fact]
    public async Task Write_KeepsTheTableOfContentsFlatWithoutParts()
    {
        using var epub = await WriteArchiveAsync(SampleBooks.WithChapters(coverImagePath: null));

        Assert.Single(epub.Xml("OEBPS/nav.xhtml").Descendants(_xhtml + "ol"));
    }

    [Fact]
    public async Task Write_SetsTheFirstHeadingAsMainHeadingAndEscapesTheText()
    {
        using var epub = await WriteArchiveAsync(SampleBooks.WithChapters(coverImagePath: null));

        var section = epub.Xml("OEBPS/section-002.xhtml").Descendants(_xhtml + "section").Single();
        Assert.Equal("chapter", section.Attribute(_ops + "type")?.Value);
        Assert.Equal(["h1", "h2", "p", "p"], section.Elements().Select(element => element.Name.LocalName));
        Assert.Equal("»Look!« said Anna. \"Tom & Jerry <both> were there\" – and the gulls rose.", section.Elements().Last().Value);
        Assert.Contains("Tom &amp; Jerry &lt;both&gt;", epub.Text("OEBPS/section-002.xhtml"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Write_DoesNotMarkTheTextBeforeTheFirstChapterAsChapter()
    {
        using var epub = await WriteArchiveAsync(SampleBooks.WithChapters(coverImagePath: null));

        var section = epub.Xml("OEBPS/section-001.xhtml").Descendants(_xhtml + "section").Single();
        Assert.Null(section.Attribute(_ops + "type"));
        Assert.Equal("en", epub.Xml("OEBPS/section-001.xhtml").Root?.Attribute("lang")?.Value);
    }

    [Fact]
    public async Task Write_LeavesOutAuthorAndCoverAndFallsBackToAnUndeterminedLanguage()
    {
        using var epub = await WriteArchiveAsync(SampleBooks.Plain());

        var package = epub.Xml("OEBPS/content.opf").Root!;
        var metadata = package.Element(_opf + "metadata")!;
        Assert.Null(metadata.Element(_dc + "creator"));
        Assert.Null(Meta(metadata, "name", "cover"));
        Assert.Equal("und", metadata.Element(_dc + "language")?.Value);
        Assert.DoesNotContain("OEBPS/cover.xhtml", epub.Names);
        Assert.Equal("Untitled notes", Assert.Single(epub.Xml("OEBPS/nav.xhtml").Descendants(_xhtml + "a")).Value);
    }

    [Fact]
    public async Task Write_GivesABookWithoutTextOneSectionWithItsTitle()
    {
        using var epub = await WriteArchiveAsync(SampleBooks.Empty());

        var heading = Assert.Single(epub.Xml("OEBPS/section-001.xhtml").Descendants(_xhtml + "h1"));
        Assert.Equal("Empty book", heading.Value);
        Assert.Single(epub.Xml("OEBPS/content.opf").Root!.Element(_opf + "spine")!.Elements());
    }

    [Fact]
    public async Task Write_LeavesOutCharactersXmlDoesNotAllow()
    {
        var page = Guid.CreateVersion7();
        var text = new ChapterText(null, null, [SampleBooks.Body(page, "Stray\u0001 control\u000B characters 😀")]);
        var document = SampleBooks.Plain() with { Title = "Notes\u0002", Sections = [text] };

        using var epub = await WriteArchiveAsync(document);

        Assert.Equal("Stray control characters 😀", epub.Xml("OEBPS/section-001.xhtml").Descendants(_xhtml + "p").Single().Value);
        Assert.Equal("Notes", epub.Xml("OEBPS/content.opf").Descendants(_dc + "title").Single().Value);
    }

    [Fact]
    public async Task Write_ShowsIllustrationsAsPicturesAtTheirPlace()
    {
        using var epub = await WriteArchiveAsync(SampleBooks.WithIllustrations(SampleBooks.WriteCover(_directory)));

        var section = epub.Xml("OEBPS/section-001.xhtml").Descendants(_xhtml + "section").Single();
        Assert.Equal(["h1", "p", "figure", "p", "figure", "p", "figure"], section.Elements().Select(element => element.Name.LocalName));
        var images = section.Descendants(_xhtml + "img").ToList();
        Assert.Equal(
            ["images/illustration-001.jpg", "images/illustration-002.jpg", "images/illustration-003.jpg"],
            images.Select(image => image.Attribute("src")?.Value));
        Assert.All(images, image => Assert.Equal("Abbildung", image.Attribute("alt")?.Value));
        Assert.All(section.Elements(_xhtml + "figure"), figure => Assert.Equal("illustration", figure.Attribute("class")?.Value));
        Assert.Equal(Convert.FromBase64String(SampleBooks.CoverJpegBase64), epub.Data("OEBPS/images/illustration-003.jpg"));
    }

    [Fact]
    public async Task Write_ListsThePicturesInTheManifestButNotInTheSpine()
    {
        using var epub = await WriteArchiveAsync(SampleBooks.WithIllustrations(SampleBooks.WriteCover(_directory)));

        var package = epub.Xml("OEBPS/content.opf").Root!;
        var items = package.Element(_opf + "manifest")!.Elements(_opf + "item").ToList();
        Assert.Equal("image/jpeg", Item(items, "images/illustration-001.jpg").Attribute("media-type")?.Value);
        Assert.Equal("illustration-002", Item(items, "images/illustration-002.jpg").Attribute("id")?.Value);
        Assert.Equal(3, items.Count(item => item.Attribute("href")!.Value.StartsWith("images/", StringComparison.Ordinal)));
        Assert.Equal(["section-001"], package.Element(_opf + "spine")!.Elements(_opf + "itemref").Select(item => item.Attribute("idref")?.Value));
    }

    [Fact]
    public async Task Write_LeavesOutPicturesNoSectionPlacesAndNamesThemInTheBooksLanguage()
    {
        var cover = SampleBooks.WriteCover(_directory);
        var page = Guid.CreateVersion7();
        var unplaced = new EpubIllustration(Guid.CreateVersion7(), cover);
        var placed = new EpubIllustration(page, cover);
        var document = SampleBooks.Plain() with
        {
            Language = "en-GB",
            Sections = [new ChapterText(null, null, [SampleBooks.Illustration(page)])],
            Illustrations = [unplaced, placed],
        };

        using var epub = await WriteArchiveAsync(document);

        Assert.Equal(["OEBPS/images/illustration-001.jpg"], epub.Names.Where(name => name.Contains("images/", StringComparison.Ordinal)));
        Assert.Equal("Illustration", epub.Xml("OEBPS/section-001.xhtml").Descendants(_xhtml + "img").Single().Attribute("alt")?.Value);
    }

    [Fact]
    public async Task Write_TellsAPictureWithinATextPageFromThePageItself()
    {
        var cover = SampleBooks.WriteCover(_directory);
        var page = Guid.CreateVersion7();
        var picture = Guid.CreateVersion7();
        var document = SampleBooks.Plain() with
        {
            Sections =
            [
                new ChapterText(
                    null,
                    null,
                    [SampleBooks.Body(page, "Text."), SampleBooks.Illustration(page), SampleBooks.Picture(page, picture), SampleBooks.Picture(page, Guid.CreateVersion7())]),
            ],
            Illustrations = [new EpubIllustration(page, cover, picture)],
        };

        using var epub = await WriteArchiveAsync(document);

        var section = epub.Xml("OEBPS/section-001.xhtml").Descendants(_xhtml + "section").Single();
        Assert.Equal(["p", "figure"], section.Elements().Select(element => element.Name.LocalName));
        Assert.Equal(["OEBPS/images/illustration-001.jpg"], epub.Names.Where(name => name.Contains("images/", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task Write_HandlesAThousandChapters()
    {
        var page = Guid.CreateVersion7();
        var sections = Enumerable.Range(1, 1000)
            .Select(number => new ChapterText(Guid.CreateVersion7(), $"Chapter {number}", [SampleBooks.Heading(page, $"Chapter {number}"), SampleBooks.Body(page, "Text.")]))
            .ToList();

        using var epub = await WriteArchiveAsync(SampleBooks.Plain() with { Sections = sections });

        Assert.Contains("OEBPS/section-1000.xhtml", epub.Names);
        Assert.Equal(1000, epub.Xml("OEBPS/nav.xhtml").Descendants(_xhtml + "li").Count());
    }

    [Fact]
    public async Task Write_StopsWhenCancelled()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        using var output = new MemoryStream();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => new EpubWriter().WriteAsync(SampleBooks.WithChapters(null), output, cancellation.Token));
    }

    private static XElement? Meta(XElement metadata, string attribute, string value)
    {
        return metadata.Elements(_opf + "meta").FirstOrDefault(meta => meta.Attribute(attribute)?.Value == value);
    }

    private static XElement Item(List<XElement> items, string href)
    {
        return items.Single(item => item.Attribute("href")?.Value == href);
    }

    private static async Task<byte[]> WriteAsync(EpubDocument document)
    {
        using var output = new MemoryStream();
        await new EpubWriter().WriteAsync(document, output, Ct);

        return output.ToArray();
    }

    private static async Task<EpubArchive> WriteArchiveAsync(EpubDocument document)
    {
        return new EpubArchive(await WriteAsync(document));
    }

    private static string Label(XElement item)
    {
        return item.Element(_xhtml + "a")!.Value;
    }

    private static string[] Nested(XElement item)
    {
        return [.. item.Element(_xhtml + "ol")!.Elements(_xhtml + "li").Select(Label)];
    }
}
