using System.IO.Compression;
using Bindery.Core.Reading;

namespace Bindery.Epub.Reading;

/// <inheritdoc cref="IEpubReader"/>
internal sealed class EpubReader : IEpubReader
{
    public Task<EpubOutline> ReadOutlineAsync(string filePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        // Unzipping and parsing are blocking; keep them off the caller's (possibly UI) thread.
        return Task.Run(() => ReadOutline(filePath, cancellationToken), cancellationToken);
    }

    public Task<byte[]?> ReadEntryAsync(string filePath, string entryName, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(entryName);

        return Task.Run(() => ReadEntry(filePath, entryName), cancellationToken);
    }

    private static EpubOutline ReadOutline(string filePath, CancellationToken cancellationToken)
    {
        using var archive = ZipFile.OpenRead(filePath);
        var package = PackageReader.Read(archive);
        var contents = NavigationReader.Read(archive, package);
        var sections = new List<EpubSectionInfo>(package.Spine.Count);
        var paragraphs = 0;
        var characters = 0L;

        foreach (var entryName in package.Spine)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var counts = SectionCounter.Count(EpubArchive.GetEntry(archive, entryName));
            var label = contents.FirstOrDefault(entry => entry.SectionIndex == sections.Count)?.Label;
            sections.Add(new EpubSectionInfo(sections.Count, entryName, label, paragraphs, counts.Paragraphs, characters, counts.Characters));
            paragraphs += counts.Paragraphs;
            characters += counts.Characters;
        }

        return new EpubOutline(package.Title, package.Language, sections, contents);
    }

    private static byte[]? ReadEntry(string filePath, string entryName)
    {
        using var archive = ZipFile.OpenRead(filePath);

        if (archive.GetEntry(entryName) is not { } entry)
        {
            return null;
        }

        using var stream = entry.Open();
        using var buffer = new MemoryStream(checked((int)entry.Length));
        stream.CopyTo(buffer);

        return buffer.ToArray();
    }
}
