namespace Bindery.App.Features.Scan;

/// <summary>
/// A capture in the thumbnail strip of the scan screen.
/// </summary>
/// <param name="CaptureId">The capture shown.</param>
/// <param name="ThumbnailPath">Path of its preview image, or <see langword="null"/> if there is none.</param>
/// <param name="Number">One-based number of the capture within the book.</param>
public sealed record RecentCaptureItem(Guid CaptureId, string? ThumbnailPath, int Number);
