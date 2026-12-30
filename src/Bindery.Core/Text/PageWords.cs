namespace Bindery.Core.Text;

/// <summary>
/// The whole words of one page, for the check for misread words (<see cref="IWordSuggester"/>). Parts of a word
/// broken at a line end are left out: every word here stands complete in a line of the page's text.
/// </summary>
/// <param name="PageId">The page.</param>
/// <param name="Words">The words; empty for a blank page.</param>
/// <param name="IsChecked">
/// Whether the user checked the text (edited it). A checked page gets no suggestions; its words still tell how the
/// book spells them.
/// </param>
public sealed record PageWords(Guid PageId, IReadOnlyList<RecognizedWord> Words, bool IsChecked);
