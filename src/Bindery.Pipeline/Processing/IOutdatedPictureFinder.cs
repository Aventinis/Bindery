namespace Bindery.Pipeline.Processing;

/// <summary>
/// Searches recognized text pages for pictures (#92) when they were searched with older rules – or never, because
/// they were recognized before the search existed –, a page at a time, while nothing waits for recognition.
/// </summary>
internal interface IOutdatedPictureFinder
{
    /// <summary>Searches up to one batch of outdated pages again.</summary>
    /// <returns>Whether there were outdated pages; more may be left.</returns>
    Task<bool> FindBatchAsync(CancellationToken cancellationToken = default);
}
