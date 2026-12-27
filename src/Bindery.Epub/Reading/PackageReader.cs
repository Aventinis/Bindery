using System.IO.Compression;
using System.Xml.Linq;

namespace Bindery.Epub.Reading;

/// <summary>Reads the container and the package document (metadata, manifest, spine).</summary>
internal static class PackageReader
{
    private const string ContainerEntry = "META-INF/container.xml";

    private static readonly XNamespace _container = "urn:oasis:names:tc:opendocument:xmlns:container";
    private static readonly XNamespace _opf = "http://www.idpf.org/2007/opf";
    private static readonly XNamespace _dc = "http://purl.org/dc/elements/1.1/";

    public static PackageInfo Read(ZipArchive archive)
    {
        var packageEntry = FindPackage(archive);
        var package = Load(archive, packageEntry);
        var metadata = package.Root?.Element(_opf + "metadata");
        var manifest = package.Root?.Element(_opf + "manifest")?.Elements(_opf + "item").ToList() ?? [];
        var items = manifest
            .Where(item => item.Attribute("id") is not null && item.Attribute("href") is not null)
            .ToDictionary(item => (string)item.Attribute("id")!, item => EpubArchive.Resolve(packageEntry, (string)item.Attribute("href")!));

        var spine = package.Root?.Element(_opf + "spine")?.Elements(_opf + "itemref")
            .Select(itemref => (string?)itemref.Attribute("idref"))
            .Where(idref => idref is not null && items.ContainsKey(idref))
            .Select(idref => items[idref!])
            .ToList() ?? [];

        var navigation = manifest
            .Where(item => ((string?)item.Attribute("properties"))?.Split(' ').Contains("nav") == true)
            .Select(item => (string?)item.Attribute("id"))
            .Where(id => id is not null && items.ContainsKey(id))
            .Select(id => items[id!])
            .FirstOrDefault();

        return new PackageInfo(
            ((string?)metadata?.Element(_dc + "title"))?.Trim() ?? string.Empty,
            ((string?)metadata?.Element(_dc + "language"))?.Trim() ?? string.Empty,
            spine,
            navigation);
    }

    private static string FindPackage(ZipArchive archive)
    {
        var container = Load(archive, ContainerEntry);

        return (string?)container.Descendants(_container + "rootfile").FirstOrDefault()?.Attribute("full-path")
            ?? throw new InvalidDataException("The e-book's container names no package document.");
    }

    private static XDocument Load(ZipArchive archive, string entryName)
    {
        using var reader = EpubArchive.OpenXml(EpubArchive.GetEntry(archive, entryName));

        return XDocument.Load(reader);
    }
}
