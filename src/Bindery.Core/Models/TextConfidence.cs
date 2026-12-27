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

    /// <summary>Whether a page text from <paramref name="source"/> with <paramref name="confidence"/> is uncertain.</summary>
    public static bool IsUncertain(PageTextSource source, double? confidence)
    {
        return source == PageTextSource.Ocr && confidence < MinConfidence;
    }
}
