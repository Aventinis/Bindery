namespace Bindery.Core.Models;

/// <summary>
/// The one rule which page texts are uncertain and worth checking against the photo: recognized text whose
/// average word confidence is below <see cref="MinConfidence"/>. A text the user edited counts as checked; a
/// text without a confidence (e.g. a blank page, which has no words) is never uncertain.
/// </summary>
public static class TextConfidence
{
    /// <summary>
    /// Recognized text below this average word confidence is uncertain. On the live captures this marks roughly
    /// the weakest fifth of the text pages; the benchmark pages all lie above it.
    /// </summary>
    public const double MinConfidence = 0.7;

    /// <summary>
    /// A recognized word below this confidence is uncertain and marked in the review. On a book of 400 pages (#56)
    /// this marks about one word per page, almost half of them unknown to a dictionary (5 % of all words are).
    /// </summary>
    public const double MinWordConfidence = 0.5;

    /// <summary>Whether a page text from <paramref name="source"/> with <paramref name="confidence"/> is uncertain.</summary>
    public static bool IsUncertain(PageTextSource source, double? confidence)
    {
        return source == PageTextSource.Ocr && confidence < MinConfidence;
    }

    /// <summary>Whether a recognized word with <paramref name="confidence"/> is uncertain; unknown confidence is not.</summary>
    public static bool IsUncertainWord(double? confidence)
    {
        return confidence < MinWordConfidence;
    }
}
