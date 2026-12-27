using System.Xml.Linq;

namespace Bindery.Epub.Writing;

/// <summary>The table of contents: one entry per section, in reading order.</summary>
internal static class NavigationDocument
{
    public static XDocument Create(string title, string language, IReadOnlyList<EpubSection> sections)
    {
        ArgumentNullException.ThrowIfNull(sections);

        var entries = sections.Select(Entry);
        var navigation = XhtmlPage.Element(
            "nav",
            new XAttribute(XhtmlPage.Ops + "type", "toc"),
            new XAttribute("id", "toc"),
            XhtmlPage.Element("h1", title),
            XhtmlPage.Element("ol", entries));

        return XhtmlPage.Create(title, language, XhtmlPage.Element("body", navigation));
    }

    private static XElement Entry(EpubSection section)
    {
        return XhtmlPage.Element("li", XhtmlPage.Element("a", new XAttribute("href", section.FileName), section.Label));
    }
}
