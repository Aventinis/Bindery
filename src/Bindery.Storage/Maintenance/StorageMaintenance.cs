using Bindery.Core.Storage;
using Bindery.Storage.Database;
using Bindery.Storage.Files;

namespace Bindery.Storage.Maintenance;

/// <inheritdoc cref="IStorageMaintenance"/>
internal sealed class StorageMaintenance(
    StorageOptions options,
    SqliteConnectionFactory connections,
    IBookFileStore files) : IStorageMaintenance
{
    private static readonly BookFileKind[] _allKinds =
        [BookFileKind.Capture, BookFileKind.Page, BookFileKind.Thumbnail, BookFileKind.Export];

    public async Task<StorageCleanupResult> CleanUpAsync(DateTimeOffset writtenBefore, CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(options.BooksDirectory))
        {
            return StorageCleanupResult.Empty;
        }

        // Ids are loaded before the directories are read. A row added afterwards belongs to a file written
        // after the cut-off, which is skipped anyway.
        var known = await KnownIds.LoadAsync(connections, cancellationToken);
        var cutoff = writtenBefore.UtcDateTime;
        var deletedFiles = 0;
        var deletedDirectories = 0;

        foreach (var directory in Directory.EnumerateDirectories(options.BooksDirectory))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!Guid.TryParseExact(Path.GetFileName(directory), "D", out var bookId))
            {
                continue;
            }

            if (!known.Books.Contains(bookId))
            {
                deletedDirectories += DeleteOrphanedBookDirectory(directory, cutoff);
                continue;
            }

            deletedFiles += CleanUpBook(bookId, known, cutoff);
        }

        return new StorageCleanupResult(deletedFiles, deletedDirectories);
    }

    private int CleanUpBook(Guid bookId, KnownIds known, DateTime cutoff)
    {
        var deleted = DeleteTemporaryFiles(bookId, cutoff);

        deleted += DeleteUnreferenced(bookId, BookFileKind.Capture, known.Captures.Contains, cutoff);
        deleted += DeleteUnreferenced(bookId, BookFileKind.Page, known.Pages.Contains, cutoff);
        deleted += DeleteUnreferenced(bookId, BookFileKind.Thumbnail, known.IsCaptureOrPage, cutoff);

        return deleted;
    }

    private int DeleteUnreferenced(Guid bookId, BookFileKind kind, Func<Guid, bool> isReferenced, DateTime cutoff)
    {
        var deleted = 0;

        foreach (var (fileId, path) in files.GetFiles(bookId, kind))
        {
            if (!isReferenced(fileId) && TryDelete(path, cutoff))
            {
                deleted++;
            }
        }

        return deleted;
    }

    private int DeleteTemporaryFiles(Guid bookId, DateTime cutoff)
    {
        var deleted = 0;

        foreach (var kind in _allKinds)
        {
            var directory = files.GetDirectory(bookId, kind);

            if (!Directory.Exists(directory))
            {
                continue;
            }

            foreach (var path in Directory.EnumerateFiles(directory).Where(BookFileStore.IsTemporaryFile))
            {
                if (TryDelete(path, cutoff))
                {
                    deleted++;
                }
            }
        }

        return deleted;
    }

    private static int DeleteOrphanedBookDirectory(string directory, DateTime cutoff)
    {
        var hasRecentFiles = Directory
            .EnumerateFiles(directory, "*", SearchOption.AllDirectories)
            .Any(path => File.GetLastWriteTimeUtc(path) >= cutoff);

        if (hasRecentFiles)
        {
            return 0;
        }

        Directory.Delete(directory, recursive: true);

        return 1;
    }

    private static bool TryDelete(string path, DateTime cutoff)
    {
        if (File.GetLastWriteTimeUtc(path) >= cutoff)
        {
            return false;
        }

        File.Delete(path);

        return true;
    }
}
