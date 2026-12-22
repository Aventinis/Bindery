using Bindery.Core.Storage;

namespace Bindery.Storage.Files;

/// <inheritdoc cref="IBookFileStore"/>
internal sealed class BookFileStore(StorageOptions options) : IBookFileStore
{
    private const string TemporarySuffix = ".tmp";
    private const int MaxExtensionLength = 10;
    private const int CopyBufferSize = 81920;

    public string GetBookDirectory(Guid bookId)
    {
        return Path.Combine(options.BooksDirectory, bookId.ToString("D"));
    }

    public string GetDirectory(Guid bookId, BookFileKind kind)
    {
        return Path.Combine(GetBookDirectory(bookId), GetFolderName(kind));
    }

    public string GetFilePath(Guid bookId, BookFileKind kind, Guid fileId, string extension)
    {
        ValidateExtension(extension);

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
        ArgumentNullException.ThrowIfNull(content);

        var path = GetFilePath(bookId, kind, fileId, extension);
        var temporaryPath = path + TemporarySuffix;
        Directory.CreateDirectory(GetDirectory(bookId, kind));

        try
        {
            await CopyToFileAsync(content, temporaryPath, cancellationToken);
            File.Move(temporaryPath, path, overwrite: true);

            return path;
        }
        catch
        {
            File.Delete(temporaryPath);
            throw;
        }
    }

    public string? FindFile(Guid bookId, BookFileKind kind, Guid fileId)
    {
        return EnumerateFiles(bookId, kind, fileId)
            .FirstOrDefault(path => !path.EndsWith(TemporarySuffix, StringComparison.Ordinal));
    }

    public void DeleteFiles(Guid bookId, BookFileKind kind, Guid fileId)
    {
        foreach (var path in EnumerateFiles(bookId, kind, fileId))
        {
            File.Delete(path);
        }
    }

    public void DeleteBookFiles(Guid bookId)
    {
        var directory = GetBookDirectory(bookId);

        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private string[] EnumerateFiles(Guid bookId, BookFileKind kind, Guid fileId)
    {
        var directory = GetDirectory(bookId, kind);

        if (!Directory.Exists(directory))
        {
            return [];
        }

        return Directory.GetFiles(directory, fileId.ToString("D") + ".*");
    }

    private static async Task CopyToFileAsync(Stream content, string path, CancellationToken cancellationToken)
    {
        await using var file = new FileStream(
            path,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            CopyBufferSize,
            FileOptions.Asynchronous);

        await content.CopyToAsync(file, CopyBufferSize, cancellationToken);

        // Make sure the data is on disk before the file is moved into place.
        file.Flush(flushToDisk: true);
    }

    private static string GetFolderName(BookFileKind kind)
    {
        return kind switch
        {
            BookFileKind.Capture => "captures",
            BookFileKind.Page => "pages",
            BookFileKind.Thumbnail => "thumbs",
            BookFileKind.Export => "export",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown file kind."),
        };
    }

    private static void ValidateExtension(string extension)
    {
        var isValid = extension.Length is > 1 and <= MaxExtensionLength
            && extension[0] == '.'
            && extension.Skip(1).All(char.IsAsciiLetterOrDigit);

        if (!isValid)
        {
            throw new ArgumentException($"'{extension}' is not a valid file extension such as '.jpg'.", nameof(extension));
        }
    }
}
