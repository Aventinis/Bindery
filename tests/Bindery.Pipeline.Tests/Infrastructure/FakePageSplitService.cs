using Bindery.Core.Models;
using Bindery.Core.Splitting;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>
/// Records which captures were split.
/// </summary>
internal sealed class FakePageSplitService : IPageSplitService
{
    public List<ScanCapture> SplitCaptures { get; } = [];

    /// <summary>If set, splitting throws it.</summary>
    public Exception? Failure { get; set; }

    public Task<CaptureSplit?> EnsurePagesAsync(ScanCapture capture, CancellationToken cancellationToken = default)
    {
        SplitCaptures.Add(capture);

        return Failure is null ? Task.FromResult<CaptureSplit?>(null) : Task.FromException<CaptureSplit?>(Failure);
    }

    public Task<CaptureSplit?> GetSplitAsync(Guid captureId, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public Task<CaptureSplit> SetManualSplitAsync(Guid captureId, double splitX, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public Task<CaptureSplit> RedetectAsync(Guid captureId, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }
}
