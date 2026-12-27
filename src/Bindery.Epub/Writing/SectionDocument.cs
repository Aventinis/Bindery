using System.Xml.Linq;
using Bindery.Core.Text;

namespace Bindery.Epub.Writing;

/// <summary>
/// The document of one section: its first heading is the main heading (<c>h1</c>), later headings are
/// <c>h2</c>, running text is <c>p</c>. The chapter title is not added – the printed heading is in the text.
/// A section without text shows its label as heading, so its page is not blank.
/// </summary>
internal static class SectionDocument
{
    public static XDocument Create(EpubSection section, string language)
    {
        ArgumentNullException.ThrowIfNull(section);

        var content = XhtmlPage.Element("section");

        if (section.IsChapter)
        {
            content.Add(new XAttribute(XhtmlPage.Ops + "type", "chapter"));
        }

        content.Add(Blocks(section));

        return XhtmlPage.Create(section.Label, language, XhtmlPage.Element("body", content));
    }

    private static List<XElement> Blocks(EpubSection section)
    {
        var blocks = new List<XElement>();
        var headingSeen = false;

        foreach (var paragraph in section.Text.Paragraphs)
        {
            var text = XmlText.Clean(paragraph.Text).Trim();

            if (text.Length == 0)
            {
                continue;
            }

            if (paragraph.Kind == TextParagraphKind.Heading)
            {
                blocks.Add(XhtmlPage.Element(headingSeen ? "h2" : "h1", text));
                headingSeen = true;
            }
            else
            {
                blocks.Add(XhtmlPage.Element("p", text));
            }
        }

        if (blocks.Count == 0)
        {
            blocks.Add(XhtmlPage.Element("h1", section.Label));
        }

        return blocks;
    }
}
