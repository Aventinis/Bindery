namespace Bindery.Core.Text;

/// <summary>
/// The words of one page that were probably misread, each with the word it most likely is.
/// </summary>
/// <param name="PageId">The page.</param>
/// <param name="Suggestions">The suggestions in the order their words first occur on the page; never empty.</param>
public sealed record PageWordSuggestions(Guid PageId, IReadOnlyList<WordSuggestion> Suggestions);
