using System.Xml.Linq;

namespace Bindery.Epub.Writing;

/// <summary>The frame of every XHTML document of the e-book: language, title and the stylesheet.</summary>
internal static class XhtmlPage
{
    public static readonly XNamespace Xhtml = "http://www.w3.org/1999/xhtml";

    public static readonly XNamespace Ops = "http://www.idpf.org/2007/ops";

    /// <summary>A document with <paramref name="body"/> as the content of its <c>body</c>.</summary>
    public static XDocument Create(string title, string language, XElement body)
    {
        var head = new XElement(
            Xhtml + "head",
            new XElement(Xhtml + "title", title),
            new XElement(
                Xhtml + "link",
                new XAttribute("rel", "stylesheet"),
                new XAttribute("type", EpubPaths.CssMediaType),
                new XAttribute("href", EpubPaths.Stylesheet)));

        var html = new XElement(
            Xhtml + "html",
            new XAttribute(XNamespace.Xmlns + "epub", Ops),
            new XAttribute("lang", language),
            new XAttribute(XNamespace.Xml + "lang", language),
            head,
            body);

        return new XDocument(new XDocumentType("html", null, null, null), html);
    }

    /// <summary>An element of the XHTML namespace.</summary>
    public static XElement Element(string name, params object?[] content)
    {
        return new XElement(Xhtml + name, content);
    }
}
