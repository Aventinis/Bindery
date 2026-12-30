namespace Bindery.Core.Storage;

/// <summary>
/// A recognized page whose stored text and suggested role come from older derivation rules.
/// </summary>
/// <param name="PageId">The page to derive again.</param>
/// <param name="BookId">The book it belongs to, for progress reports.</param>
public sealed record OutdatedPage(Guid PageId, Guid BookId);
