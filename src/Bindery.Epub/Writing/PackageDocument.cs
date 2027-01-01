using System.Globalization;
using System.Xml.Linq;
using Bindery.Core.Export;

namespace Bindery.Epub.Writing;

/// <summary>
/// The package document (<c>content.opf</c>): metadata, the list of files and the reading order. Besides the
/// EPUB 3 cover property it names the cover the EPUB 2 way (<c>meta name="cover"</c>), which older readers use.
/// </summary>
internal static class PackageDocument
{
    private const string BookIdentifier = "book-id";

    private const string CoverImageId = "cover-image";

    private const string CoverPageId = "cover";

    private static readonly XNamespace _opf = "http://www.idpf.org/2007/opf";

    private static readonly XNamespace _dc = "http://purl.org/dc/elements/1.1/";

    public static XDocument Create(
        EpubDocument document,
        string language,
        IReadOnlyList<EpubSection> sections,
        IReadOnlyList<EpubPicture> pictures,
        bool hasCover)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(sections);

        var package = new XElement(
            _opf + "package",
            new XAttribute("version", "3.0"),
            new XAttribute("unique-identifier", BookIdentifier),
            new XAttribute(XNamespace.Xml + "lang", language),
            Metadata(document, language, hasCover),
            Manifest(sections, pictures, hasCover),
            Spine(sections, hasCover));

        return new XDocument(package);
    }

    /// <summary>The time format EPUB requires for <c>dcterms:modified</c>: UTC, to the second.</summary>
    public static string FormatModified(DateTimeOffset modified)
    {
        return modified.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
    }

    private static XElement Metadata(EpubDocument document, string language, bool hasCover)
    {
        var metadata = new XElement(
            _opf + "metadata",
            new XAttribute(XNamespace.Xmlns + "dc", _dc),
            new XElement(_dc + "identifier", new XAttribute("id", BookIdentifier), $"urn:uuid:{document.Id:D}"),
            new XElement(_dc + "title", XmlText.Clean(document.Title)));

        if (!string.IsNullOrWhiteSpace(document.Author))
        {
            metadata.Add(new XElement(_dc + "creator", XmlText.Clean(document.Author.Trim())));
        }

        metadata.Add(
            new XElement(_dc + "language", language),
            new XElement(_opf + "meta", new XAttribute("property", "dcterms:modified"), FormatModified(document.Modified)));

        if (hasCover)
        {
            metadata.Add(new XElement(_opf + "meta", new XAttribute("name", "cover"), new XAttribute("content", CoverImageId)));
        }

        return metadata;
    }

    private static XElement Manifest(IReadOnlyList<EpubSection> sections, IReadOnlyList<EpubPicture> pictures, bool hasCover)
    {
        var manifest = new XElement(
            _opf + "manifest",
            Item("nav", EpubPaths.Navigation, EpubPaths.XhtmlMediaType, "nav"),
            Item("style", EpubPaths.Stylesheet, EpubPaths.CssMediaType));

        if (hasCover)
        {
            manifest.Add(
                Item(CoverImageId, EpubPaths.CoverImage, EpubPaths.JpegMediaType, "cover-image"),
                Item(CoverPageId, EpubPaths.CoverPage, EpubPaths.XhtmlMediaType));
        }

        manifest.Add(pictures.Select(picture => Item(picture.Id, picture.FileName, EpubPaths.JpegMediaType)));
        manifest.Add(sections.Select(section => Item(section.Id, section.FileName, EpubPaths.XhtmlMediaType)));

        return manifest;
    }

    private static XElement Spine(IReadOnlyList<EpubSection> sections, bool hasCover)
    {
        var spine = new XElement(_opf + "spine");

        if (hasCover)
        {
            spine.Add(ItemRef(CoverPageId));
        }

        spine.Add(sections.Select(section => ItemRef(section.Id)));

        return spine;
    }

    private static XElement Item(string id, string href, string mediaType, string? properties = null)
    {
        var item = new XElement(
            _opf + "item",
            new XAttribute("id", id),
            new XAttribute("href", href),
            new XAttribute("media-type", mediaType));

        if (properties is not null)
        {
            item.Add(new XAttribute("properties", properties));
        }

        return item;
    }

    private static XElement ItemRef(string id)
    {
        return new XElement(_opf + "itemref", new XAttribute("idref", id));
    }
}
