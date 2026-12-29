namespace Bindery.Core.Scanning;

/// <summary>
/// Progress of scanning a book.
/// </summary>
/// <param name="CaptureCount">Number of photos taken.</param>
/// <param name="PageCount">Number of book pages these photos contain (two per double page).</param>
/// <param name="RecentCaptures">The latest captures in reading order, the newest last.</param>
public sealed record ScanSummary(
    int CaptureCount,
    int PageCount,
    IReadOnlyList<CaptureThumbnail> RecentCaptures);
