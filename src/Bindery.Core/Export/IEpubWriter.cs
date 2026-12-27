namespace Bindery.Core.Export;

/// <summary>
/// Writes an EPUB 3 e-book: a table of contents from the chapters, one document per section and the cover.
/// </summary>
public interface IEpubWriter
{
    /// <summary>
    /// Writes <paramref name="document"/> as EPUB to <paramref name="destination"/>, which should be seekable
    /// (e.g. a file) so that every entry of the archive gets its sizes in its header.
    /// </summary>
    Task WriteAsync(EpubDocument document, Stream destination, CancellationToken cancellationToken = default);
}
