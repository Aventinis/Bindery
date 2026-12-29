using Bindery.Core.Models;

namespace Bindery.Core.Splitting;

/// <summary>
/// Decides which pages a capture consists of: a single-page capture is one page, a double-page capture is
/// cut along its split line into a left and a right page. Only the decision is stored (page rows and the
/// split line); page images are cut from the capture by later processing steps.
/// </summary>
public interface IPageSplitService
{
    /// <summary>
    /// Makes sure the capture has its pages and, for a double page, a split line (detecting the gutter if
    /// there is none). Does nothing if both already exist, so it can be called again after an interruption.
    /// Returns the split line, or <see langword="null"/> for a single-page capture.
    /// </summary>
    /// <exception cref="FileNotFoundException">The capture's image is missing.</exception>
    Task<CaptureSplit?> EnsurePagesAsync(ScanCapture capture, CancellationToken cancellationToken = default);

    /// <summary>Returns the split line of a capture, or <see langword="null"/> if it has none yet.</summary>
    Task<CaptureSplit?> GetSplitAsync(Guid captureId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stores a split line set by the user and marks the capture's pages for processing again.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="splitX"/> is not between 0 and 1.</exception>
    /// <exception cref="Storage.EntityNotFoundException">The capture does not exist.</exception>
    Task<CaptureSplit> SetManualSplitAsync(Guid captureId, double splitX, CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces the split line with a fresh detection (also a manual one) and marks the capture's pages for
    /// processing again.
    /// </summary>
    /// <exception cref="Storage.EntityNotFoundException">The capture does not exist.</exception>
    Task<CaptureSplit> RedetectAsync(Guid captureId, CancellationToken cancellationToken = default);
}
