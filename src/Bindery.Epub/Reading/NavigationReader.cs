using System.IO.Compression;
using System.Xml.Linq;
using Bindery.Core.Reading;

namespace Bindery.Epub.Reading;

/// <summary>Reads the table of contents from the navigation document.</summary>
internal static class NavigationReader
{
    private static readonly XNamespace _xhtml = "http://www.w3.org/1999/xhtml";
    private static readonly XNamespace _epub = "http://www.idpf.org/2007/ops";

    /// <summary>Entries that point at a section of the spine, in document order; empty without navigation.</summary>
    public static IReadOnlyList<TocEntry> Read(ZipArchive archive, PackageInfo package)
    {
        if (package.NavigationEntry is not { } navigationEntry || archive.GetEntry(navigationEntry) is not { } entry)
        {
            return [];
        }

        using var reader = EpubArchive.OpenXml(entry);
        var document = XDocument.Load(reader);
        var toc = document
            .Descendants(_xhtml + "nav")
            .FirstOrDefault(nav => ((string?)nav.Attribute(_epub + "type"))?.Split(' ').Contains("toc") == true);

        if (toc is null)
        {
            return [];
        }

        var entries = new List<TocEntry>();

        foreach (var link in toc.Descendants(_xhtml + "a"))
        {
            var target = EpubArchive.Resolve(navigationEntry, (string?)link.Attribute("href") ?? string.Empty);
            var section = IndexOf(package.Spine, target);
            var label = string.Join(' ', link.Value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

            if (section >= 0 && label.Length > 0)
            {
                entries.Add(new TocEntry(label, section));
            }
        }

        return entries;
    }

    private static int IndexOf(IReadOnlyList<string> spine, string entryName)
    {
        for (var index = 0; index < spine.Count; index++)
        {
            if (string.Equals(spine[index], entryName, StringComparison.Ordinal))
            {
                return index;
            }
        }

        return -1;
    }
}
