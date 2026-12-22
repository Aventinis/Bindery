using Bindery.Core.Splitting;
using Bindery.Core.Storage;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>
/// Keeps split lines in a dictionary.
/// </summary>
internal sealed class InMemoryCaptureSplitRepository : ICaptureSplitRepository
{
    private readonly Dictionary<Guid, CaptureSplit> _splits = [];

    public IReadOnlyDictionary<Guid, CaptureSplit> Splits => _splits;

    public Task<CaptureSplit?> GetAsync(Guid captureId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_splits.GetValueOrDefault(captureId));
    }

    public Task SetAsync(CaptureSplit split, CancellationToken cancellationToken = default)
    {
        _splits[split.CaptureId] = split;

        return Task.CompletedTask;
    }
}
