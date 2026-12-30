namespace Bindery.Pipeline.Processing;

/// <summary>
/// Brings recognized pages up to date with the current derivation rules, a few at a time, while nothing waits
/// for recognition (#46).
/// </summary>
internal interface IOutdatedPageDeriver
{
    /// <summary>Derives up to one batch of outdated pages again from their stored layouts.</summary>
    /// <returns>Whether there were outdated pages; more may be left.</returns>
    Task<bool> DeriveBatchAsync(CancellationToken cancellationToken = default);
}
