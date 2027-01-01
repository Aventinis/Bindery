using Bindery.Core.Models;

namespace Bindery.Core.Scanning;

/// <summary>
/// Checks right after a capture whether its photo is sharp enough, page by page, so the scan screen can offer a
/// retake while the book is still open at that page. The result is a suggestion only and is not stored.
/// </summary>
public interface ICaptureSharpnessCheck
{
    /// <summary>
    /// Measures each page of the capture: both halves of a double page along its split line (the middle if it
    /// has none yet), a single page as a whole. A capture whose photo is missing or cannot be read has no pages
    /// in the result.
    /// </summary>
    Task<CaptureSharpness> CheckAsync(ScanCapture capture, CancellationToken cancellationToken = default);
}
