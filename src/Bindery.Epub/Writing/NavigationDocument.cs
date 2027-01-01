using System.Xml.Linq;

namespace Bindery.Epub.Writing;

/// <summary>
/// The table of contents: one entry per section, in reading order. The chapters after a part are listed below it, up
/// to the next part; chapters before the first part and the text before the first chapter stay at the top.
/// </summary>
internal static class NavigationDocument
{
    public static XDocument Create(string title, string language, IReadOnlyList<EpubSection> sections)
    {
        ArgumentNullException.ThrowIfNull(sections);

        var navigation = XhtmlPage.Element(
            "nav",
            new XAttribute(XhtmlPage.Ops + "type", "toc"),
            new XAttribute("id", "toc"),
            XhtmlPage.Element("h1", title),
            XhtmlPage.Element("ol", Entries(sections)));

        return XhtmlPage.Create(title, language, XhtmlPage.Element("body", navigation));
    }

    private static List<XElement> Entries(IReadOnlyList<EpubSection> sections)
    {
        var entries = new List<XElement>();
        XElement? part = null;
        var partChapters = new List<XElement>();

        foreach (var section in sections)
        {
            var entry = Entry(section);

            if (section.IsPart)
            {
                Close(part, partChapters);
                part = entry;
                entries.Add(entry);
            }
            else if (part is not null && section.IsChapter)
            {
                partChapters.Add(entry);
            }
            else
            {
                entries.Add(entry);
            }
        }

        Close(part, partChapters);

        return entries;
    }

    /// <summary>Lists the chapters below their part; a part without chapters gets no list, which EPUB forbids empty.</summary>
    private static void Close(XElement? part, List<XElement> partChapters)
    {
        if (part is not null && partChapters.Count > 0)
        {
            part.Add(XhtmlPage.Element("ol", partChapters.ToList()));
        }

        partChapters.Clear();
    }

    private static XElement Entry(EpubSection section)
    {
        return XhtmlPage.Element("li", XhtmlPage.Element("a", new XAttribute("href", section.FileName), section.Label));
    }
}
