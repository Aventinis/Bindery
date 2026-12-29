namespace Bindery.Core.Storage;

/// <summary>
/// File layout of a book: <c>books/{bookId}/captures|pages|thumbs|export</c>. Files belonging to an
/// entity are named after its id (<c>{id}{extension}</c>).
/// </summary>
public interface IBookFileStore
{
    /// <summary>Returns the root directory of a book.</summary>
    string GetBookDirectory(Guid bookId);

    /// <summary>Returns the directory for one kind of file of a book.</summary>
    string GetDirectory(Guid bookId, BookFileKind kind);

    /// <summary>Returns the path of the file of an entity, whether it exists or not.</summary>
    /// <param name="extension">File extension including the dot, e.g. <c>.jpg</c>.</param>
    string GetFilePath(Guid bookId, BookFileKind kind, Guid fileId, string extension);

    /// <summary>
    /// Streams <paramref name="content"/> to the file of an entity and returns its path. The file is
    /// written to a temporary file first and then moved into place, so an interrupted write never leaves
    /// a partial file behind.
    /// </summary>
    Task<string> WriteFileAsync(
        Guid bookId,
        BookFileKind kind,
        Guid fileId,
        string extension,
        Stream content,
        CancellationToken cancellationToken = default);

    /// <summary>Returns the path of an existing file of an entity, or <see langword="null"/>.</summary>
    string? FindFile(Guid bookId, BookFileKind kind, Guid fileId);

    /// <summary>
    /// Returns all existing files of one kind of a book by entity id, reading the directory only once.
    /// Temporary files and files not named after an id are left out.
    /// </summary>
    IReadOnlyDictionary<Guid, string> GetFiles(Guid bookId, BookFileKind kind);

    /// <summary>Deletes all files of an entity (any extension, including leftover temporary files).</summary>
    void DeleteFiles(Guid bookId, BookFileKind kind, Guid fileId);

    /// <summary>Deletes the whole directory of a book.</summary>
    void DeleteBookFiles(Guid bookId);
}
