using System.Xml.Linq;

namespace Bindery.Epub.Writing;

/// <summary>The first page: the cover image on its own.</summary>
internal static class CoverDocument
{
    public static XDocument Create(string title, string language)
    {
        var image = XhtmlPage.Element("img", new XAttribute("src", EpubPaths.CoverImage), new XAttribute("alt", title));
        var section = XhtmlPage.Element("section", new XAttribute(XhtmlPage.Ops + "type", "cover"), image);
        var body = XhtmlPage.Element("body", new XAttribute("class", "cover"), section);

        return XhtmlPage.Create(title, language, body);
    }
}
