using Bindery.Core.Splitting;

namespace Bindery.Core.Storage;

/// <summary>
/// Stores the split lines of captures. A capture's split line is deleted together with the capture.
/// </summary>
public interface ICaptureSplitRepository
{
    /// <summary>Returns the split line of a capture, or <see langword="null"/> if it has none.</summary>
    Task<CaptureSplit?> GetAsync(Guid captureId, CancellationToken cancellationToken = default);

    /// <summary>Stores the split line of a capture, replacing an existing one.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The position is not between 0 and 1.</exception>
    /// <exception cref="EntityNotFoundException">The capture does not exist.</exception>
    Task SetAsync(CaptureSplit split, CancellationToken cancellationToken = default);
}
