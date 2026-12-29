using System.IO.Compression;
using System.Xml.Linq;

namespace Bindery.Epub.Tests.Writing;

/// <summary>Reads back a written e-book.</summary>
internal sealed class EpubArchive : IDisposable
{
    private readonly ZipArchive _archive;

    public EpubArchive(byte[] bytes)
    {
        Bytes = bytes;
        _archive = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);
    }

    public byte[] Bytes { get; }

    public IReadOnlyList<string> Names => _archive.Entries.Select(entry => entry.FullName).ToList();

    public string Text(string name)
    {
        using var reader = new StreamReader(Entry(name).Open());

        return reader.ReadToEnd();
    }

    public XDocument Xml(string name)
    {
        using var stream = Entry(name).Open();

        return XDocument.Load(stream);
    }

    public byte[] Data(string name)
    {
        using var stream = Entry(name).Open();
        using var copy = new MemoryStream();
        stream.CopyTo(copy);

        return copy.ToArray();
    }

    public void Dispose()
    {
        _archive.Dispose();
    }

    private ZipArchiveEntry Entry(string name)
    {
        return _archive.GetEntry(name) ?? throw new InvalidOperationException($"The e-book has no entry {name}.");
    }
}
