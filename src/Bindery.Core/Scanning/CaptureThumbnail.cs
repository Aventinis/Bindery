using Bindery.Core.Models;

namespace Bindery.Core.Scanning;

/// <summary>
/// A capture together with its downscaled preview image.
/// </summary>
/// <param name="Capture">The stored capture.</param>
/// <param name="ThumbnailPath">Path of the preview image, or <see langword="null"/> if none could be created.</param>
public sealed record CaptureThumbnail(ScanCapture Capture, string? ThumbnailPath);
