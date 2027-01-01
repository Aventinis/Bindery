using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using Bindery.Core.Export;

namespace Bindery.Epub.Writing;

/// <inheritdoc cref="IEpubWriter"/>
/// <remarks>
/// The archive starts with the <c>mimetype</c> entry, stored without compression, as EPUB requires. Documents
/// are written one at a time straight into the archive, and the cover and the illustration pictures are streamed
/// from their files, so the writer never holds more than one section's document or any picture.
/// </remarks>
internal sealed class EpubWriter : IEpubWriter
{
    private static readonly XmlWriterSettings _xmlSettings = new()
    {
        Async = true,
        Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
        Indent = true,
    };

    public async Task WriteAsync(EpubDocument document, Stream destination, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(destination);

        var language = EpubLanguage.Resolve(document.Language);
        var title = XmlText.Clean(document.Title);
        var sections = EpubSection.From(document);
        var hasCover = document.CoverImagePath is not null;
        var pictures = EpubPicture.From(document, sections);

        await using var archive = new ZipArchive(destination, ZipArchiveMode.Create, leaveOpen: true);
        var writer = new ArchiveWriter(archive, document.Modified, cancellationToken);

        await writer.AddTextAsync(EpubPaths.MimeTypeEntry, EpubPaths.MimeType, CompressionLevel.NoCompression);
        await writer.AddXmlAsync(EpubPaths.ContainerEntry, ContainerDocument.Create());
        await writer.AddXmlAsync(Content(EpubPaths.Package), PackageDocument.Create(document, language, sections, pictures.Values.ToList(), hasCover));
        await writer.AddXmlAsync(Content(EpubPaths.Navigation), NavigationDocument.Create(title, language, sections));
        await writer.AddTextAsync(Content(EpubPaths.Stylesheet), Stylesheet.Content, CompressionLevel.Optimal);

        if (document.CoverImagePath is { } coverImage)
        {
            await writer.AddFileAsync(Content(EpubPaths.CoverImage), coverImage);
            await writer.AddXmlAsync(Content(EpubPaths.CoverPage), CoverDocument.Create(title, language));
        }

        foreach (var picture in pictures.Values)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await writer.AddFileAsync(Content(picture.FileName), picture.SourcePath);
        }

        foreach (var section in sections)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await writer.AddXmlAsync(Content(section.FileName), SectionDocument.Create(section, language, pictures));
        }
    }

    private static string Content(string fileName)
    {
        return EpubPaths.ContentFolder + fileName;
    }

    /// <summary>Adds entries to the archive, all with the e-book's time.</summary>
    private sealed class ArchiveWriter(ZipArchive archive, DateTimeOffset modified, CancellationToken cancellationToken)
    {
        public async Task AddTextAsync(string name, string text, CompressionLevel compression)
        {
            await using var stream = Open(name, compression);
            await stream.WriteAsync(Encoding.UTF8.GetBytes(text), cancellationToken);
        }

        public async Task AddXmlAsync(string name, XDocument document)
        {
            await using var stream = Open(name, CompressionLevel.Optimal);
            await using var writer = XmlWriter.Create(stream, _xmlSettings);
            await document.SaveAsync(writer, cancellationToken);
        }

        public async Task AddFileAsync(string name, string path)
        {
            await using var source = File.OpenRead(path);
            await using var stream = Open(name, CompressionLevel.NoCompression);
            await source.CopyToAsync(stream, cancellationToken);
        }

        private Stream Open(string name, CompressionLevel compression)
        {
            var entry = archive.CreateEntry(name, compression);
            entry.LastWriteTime = modified;

            return entry.Open();
        }
    }
}
