using Bindery.Core.Storage;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>
/// A simple file store on a temporary directory that removes itself when disposed.
/// </summary>
internal sealed class DirectoryBookFileStore : IBookFileStore, IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "bindery-pipeline-tests", Guid.NewGuid().ToString("N"));

    /// <summary>The temporary directory; tests may put their own files below it.</summary>
    public string Root => _root;

    public string GetBookDirectory(Guid bookId)
    {
        return Path.Combine(_root, bookId.ToString("D"));
    }

    public string GetDirectory(Guid bookId, BookFileKind kind)
    {
        return Path.Combine(GetBookDirectory(bookId), kind.ToString());
    }

    public string GetFilePath(Guid bookId, BookFileKind kind, Guid fileId, string extension)
    {
        return Path.Combine(GetDirectory(bookId, kind), fileId.ToString("D") + extension);
    }

    public async Task<string> WriteFileAsync(
        Guid bookId,
        BookFileKind kind,
        Guid fileId,
        string extension,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        var path = GetFilePath(bookId, kind, fileId, extension);
        Directory.CreateDirectory(GetDirectory(bookId, kind));

        await using var file = File.Create(path);
        await content.CopyToAsync(file, cancellationToken);

        return path;
    }

    public string? FindFile(Guid bookId, BookFileKind kind, Guid fileId)
    {
        var directory = GetDirectory(bookId, kind);

        return Directory.Exists(directory)
            ? Directory.GetFiles(directory, fileId.ToString("D") + ".*").FirstOrDefault()
            : null;
    }

    public IReadOnlyDictionary<Guid, string> GetFiles(Guid bookId, BookFileKind kind)
    {
        var directory = GetDirectory(bookId, kind);

        if (!Directory.Exists(directory))
        {
            return new Dictionary<Guid, string>();
        }

        return Directory.GetFiles(directory).ToDictionary(path => Guid.Parse(Path.GetFileNameWithoutExtension(path)));
    }

    public void DeleteFiles(Guid bookId, BookFileKind kind, Guid fileId)
    {
        var path = FindFile(bookId, kind, fileId);

        if (path is not null)
        {
            File.Delete(path);
        }
    }

    public void DeleteBookFiles(Guid bookId)
    {
        Directory.Delete(GetBookDirectory(bookId), recursive: true);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }
}
