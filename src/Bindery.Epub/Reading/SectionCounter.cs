using System.IO.Compression;
using System.Xml;

namespace Bindery.Epub.Reading;

/// <summary>
/// Counts the paragraphs (<c>p</c>, <c>h1</c>, <c>h2</c>) of a content document and their characters while
/// streaming through it, as the reader's script counts them in the page.
/// </summary>
internal static class SectionCounter
{
    private const string XhtmlNamespace = "http://www.w3.org/1999/xhtml";

    public static (int Paragraphs, int Characters) Count(ZipArchiveEntry entry)
    {
        using var reader = EpubArchive.OpenXml(entry);
        var paragraphs = 0;
        var characters = 0;
        var paragraphDepth = -1;

        while (reader.Read())
        {
            if (reader.NodeType == XmlNodeType.Element && paragraphDepth < 0 && IsParagraph(reader))
            {
                paragraphs++;

                if (!reader.IsEmptyElement)
                {
                    paragraphDepth = reader.Depth;
                }
            }
            else if (reader.NodeType == XmlNodeType.EndElement && reader.Depth == paragraphDepth)
            {
                paragraphDepth = -1;
            }
            else if (paragraphDepth >= 0 && reader.NodeType is XmlNodeType.Text or XmlNodeType.SignificantWhitespace or XmlNodeType.Whitespace)
            {
                characters += reader.Value.Length;
            }
        }

        return (paragraphs, characters);
    }

    private static bool IsParagraph(XmlReader reader)
    {
        return reader.NamespaceURI == XhtmlNamespace && reader.LocalName is "p" or "h1" or "h2";
    }
}
