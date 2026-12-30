namespace Bindery.Core.Text;

/// <summary>
/// A whole word of a page as it is checked for misreadings: without the punctuation around it.
/// </summary>
/// <param name="Text">The word, e.g. "Madchen" for "„Madchen,".</param>
/// <param name="Confidence">
/// The recognition's confidence in the word between 0 and 1, or <see langword="null"/> if unknown (text the user
/// wrote, an engine without word confidences).
/// </param>
public sealed record RecognizedWord(string Text, double? Confidence);
