namespace Bindery.Core.Storage;

/// <summary>
/// Removes what an interrupted operation may leave behind: storage writes files before their rows and
/// deletes rows before their files, so a crash can only leave orphaned files, never rows without files.
/// </summary>
public interface IStorageMaintenance
{
    /// <summary>
    /// Deletes files no row refers to (capture, page and preview images), directories of deleted books and
    /// unfinished temporary files. Only files last written before <paramref name="writtenBefore"/> are
    /// touched, so passing the app's start time never interferes with operations running meanwhile.
    /// </summary>
    Task<StorageCleanupResult> CleanUpAsync(DateTimeOffset writtenBefore, CancellationToken cancellationToken = default);
}
