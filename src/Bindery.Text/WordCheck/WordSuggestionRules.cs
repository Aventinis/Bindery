namespace Bindery.Text.WordCheck;

/// <summary>
/// When a word counts as probably misread. Measured on a book of 400 pages (#67): about one suggestion on three
/// pages, of which roughly four in five were real misreadings with the right correction.
/// </summary>
internal static class WordSuggestionRules
{
    /// <summary>A word that occurs more often than this in the book is taken as spelled right.</summary>
    public const int MaxOccurrences = 2;

    /// <summary>Only words recognized with less confidence than this get a suggestion.</summary>
    public const double MaxConfidence = 0.8;

    /// <summary>The suggested word occurs at least this often in the book …</summary>
    public const int MinSuggestionOccurrences = 3;

    /// <summary>… and at least this many times as often as the word.</summary>
    public const int MinRatio = 3;

    /// <summary>Shorter words get no suggestion.</summary>
    public const int MinLength = 2;
}
