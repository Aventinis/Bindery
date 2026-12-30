using Bindery.Core.Ocr;

namespace Bindery.Core.Text;

/// <summary>
/// A word of the page under review worth comparing with the photo.
/// </summary>
/// <param name="Word">The word as it stands in the text, without the punctuation around it.</param>
/// <param name="Kind">Why it is marked.</param>
/// <param name="Suggestion">The suggested correction, for <see cref="WordMarkKind.Suggestion"/>.</param>
/// <param name="Boxes">Where the word is in the prepared image; empty if its place is unknown.</param>
public sealed record WordMark(string Word, WordMarkKind Kind, string? Suggestion, IReadOnlyList<OcrBoundingBox> Boxes)
{
    /// <summary>Where the word first occurs as a whole word in <paramref name="text"/>, or -1.</summary>
    public int FindIn(string text)
    {
        return WordText.IndexOfWhole(text, Word);
    }
}
