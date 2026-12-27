namespace Bindery.Core.Reading;

/// <summary>
/// Reads e-book files written by Bindery for the reader. Never loads more than one document of the book at a time.
/// </summary>
public interface IEpubReader
{
    /// <summary>
    /// Reads the sections, their paragraph and character counts and the table of contents. Paragraphs are the
    /// <c>p</c>, <c>h1</c> and <c>h2</c> elements of the documents, as the reader counts them.
    /// </summary>
    /// <exception cref="InvalidDataException">The file is not a readable e-book.</exception>
    Task<EpubOutline> ReadOutlineAsync(string filePath, CancellationToken cancellationToken = default);

    /// <summary>Returns the bytes of one file inside the e-book, or <see langword="null"/> if it has no such file.</summary>
    Task<byte[]?> ReadEntryAsync(string filePath, string entryName, CancellationToken cancellationToken = default);
}
