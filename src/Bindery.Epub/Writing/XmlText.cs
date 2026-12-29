using System.Text;
using System.Xml;

namespace Bindery.Epub.Writing;

/// <summary>Makes text safe for an XML document: characters XML does not allow (e.g. stray control characters from recognition) are left out.</summary>
internal static class XmlText
{
    public static string Clean(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (text.All(XmlConvert.IsXmlChar))
        {
            return text;
        }

        var cleaned = new StringBuilder(text.Length);

        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];

            if (XmlConvert.IsXmlChar(character))
            {
                cleaned.Append(character);
            }
            else if (index + 1 < text.Length && XmlConvert.IsXmlSurrogatePair(text[index + 1], character))
            {
                cleaned.Append(character).Append(text[index + 1]);
                index++;
            }
        }

        return cleaned.ToString();
    }
}
