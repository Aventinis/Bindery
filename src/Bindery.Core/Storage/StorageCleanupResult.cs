namespace Bindery.Core.Storage;

/// <summary>
/// What a storage clean-up removed.
/// </summary>
/// <param name="DeletedFiles">Orphaned and temporary files that were deleted.</param>
/// <param name="DeletedBookDirectories">Directories of deleted books that were removed.</param>
public sealed record StorageCleanupResult(int DeletedFiles, int DeletedBookDirectories)
{
    /// <summary>Nothing had to be removed.</summary>
    public static StorageCleanupResult Empty { get; } = new(0, 0);
}
