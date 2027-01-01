using Bindery.Pipeline.Pictures;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>Returns the given pictures across a double page for every book.</summary>
internal sealed class FixedPictureSpreadFinder(params PictureSpread[] spreads) : IPictureSpreadFinder
{
    public List<PictureSpread> Spreads { get; } = [.. spreads];

    public Task<IReadOnlyList<PictureSpread>> FindAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<PictureSpread>>([.. Spreads]);
    }
}
