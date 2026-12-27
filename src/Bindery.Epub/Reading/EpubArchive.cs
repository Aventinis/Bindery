using System.IO.Compression;
using System.Xml;

namespace Bindery.Epub.Reading;

/// <summary>Finding and parsing files inside an e-book archive.</summary>
internal static class EpubArchive
{
    public static ZipArchiveEntry GetEntry(ZipArchive archive, string entryName)
    {
        return archive.GetEntry(entryName)
            ?? throw new InvalidDataException($"The e-book has no '{entryName}'.");
    }

    /// <summary>Opens an XML or XHTML file without resolving its document type.</summary>
    public static XmlReader OpenXml(ZipArchiveEntry entry)
    {
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Ignore,
            XmlResolver = null,
            IgnoreComments = true,
            CloseInput = true,
        };

        return XmlReader.Create(entry.Open(), settings);
    }

    /// <summary>Resolves <paramref name="href"/> against the folder of <paramref name="baseEntry"/>.</summary>
    public static string Resolve(string baseEntry, string href)
    {
        var path = Uri.UnescapeDataString(href.Split('#')[0]);
        var folder = baseEntry.Contains('/', StringComparison.Ordinal) ? baseEntry[..(baseEntry.LastIndexOf('/') + 1)] : string.Empty;
        var parts = new List<string>();

        foreach (var part in (folder + path).Split('/'))
        {
            if (part == "..")
            {
                if (parts.Count > 0)
                {
                    parts.RemoveAt(parts.Count - 1);
                }
            }
            else if (part is not ("." or ""))
            {
                parts.Add(part);
            }
        }

        return string.Join('/', parts);
    }
}
