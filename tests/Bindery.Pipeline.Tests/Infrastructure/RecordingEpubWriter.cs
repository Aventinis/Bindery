using System.Text;
using Bindery.Core.Export;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>
/// Writes a marker instead of an e-book and records the document and the bytes of the cover and the illustrations
/// it was given (their files are gone once the export is over); with <see cref="Fails"/> it throws halfway through.
/// </summary>
internal sealed class RecordingEpubWriter : IEpubWriter
{
    public const string Marker = "epub";

    public EpubDocument? Document { get; private set; }

    public byte[]? Cover { get; private set; }

    public Dictionary<Guid, byte[]> Illustrations { get; } = [];

    public bool Fails { get; set; }

    public async Task WriteAsync(EpubDocument document, Stream destination, CancellationToken cancellationToken = default)
    {
        Document = document;
        Cover = document.CoverImagePath is { } path ? await File.ReadAllBytesAsync(path, cancellationToken) : null;

        foreach (var illustration in document.Illustrations)
        {
            Illustrations[illustration.PageId] = await File.ReadAllBytesAsync(illustration.ImagePath, cancellationToken);
        }
        await destination.WriteAsync(Encoding.ASCII.GetBytes(Marker), cancellationToken);

        if (Fails)
        {
            throw new IOException("The disk is full.");
        }
    }
}
