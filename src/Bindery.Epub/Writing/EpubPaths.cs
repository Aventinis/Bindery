namespace Bindery.Epub.Writing;

/// <summary>Names and media types of the files in the e-book.</summary>
internal static class EpubPaths
{
    public const string MimeType = "application/epub+zip";

    public const string MimeTypeEntry = "mimetype";

    public const string ContainerEntry = "META-INF/container.xml";

    /// <summary>The folder holding the package document and the content.</summary>
    public const string ContentFolder = "OEBPS/";

    public const string Package = "content.opf";

    public const string Navigation = "nav.xhtml";

    public const string Stylesheet = "style.css";

    public const string CoverPage = "cover.xhtml";

    public const string CoverImage = "cover.jpg";

    /// <summary>The folder of the illustration pictures inside the content folder.</summary>
    public const string ImageFolder = "images/";

    public const string XhtmlMediaType = "application/xhtml+xml";

    public const string CssMediaType = "text/css";

    public const string JpegMediaType = "image/jpeg";
}
