using Bindery.Core.Imaging;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>
/// Returns fixed edge widths, one per part in order, and records what it was asked to measure.
/// </summary>
internal sealed class FakeSharpnessMeter : ISharpnessMeter
{
    /// <summary>The edge widths returned for the parts, in order; missing ones are 2 (sharp).</summary>
    public List<double?> EdgeWidths { get; } = [];

    /// <summary>If set, measuring throws it.</summary>
    public Exception? Failure { get; set; }

    public List<(string Path, IReadOnlyList<HorizontalRange> Parts)> Calls { get; } = [];

    public Task<IReadOnlyList<PartSharpness>> MeasureAsync(
        string imagePath,
        IReadOnlyList<HorizontalRange> parts,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Calls.Add((imagePath, parts));

        if (Failure is not null)
        {
            throw Failure;
        }

        IReadOnlyList<PartSharpness> result = [.. parts.Select((_, index) => new PartSharpness(WidthAt(index)))];

        return Task.FromResult(result);
    }

    private double? WidthAt(int index)
    {
        return index < EdgeWidths.Count ? EdgeWidths[index] : 2;
    }
}
