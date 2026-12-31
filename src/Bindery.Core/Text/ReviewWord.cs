using Bindery.Core.Ocr;

namespace Bindery.Core.Text;

/// <summary>
/// A recognized word of the page under review, with its place in the prepared image.
/// </summary>
/// <param name="Text">The word without the punctuation around it (<see cref="WordText.Core"/>).</param>
/// <param name="Confidence">The recognition's confidence between 0 and 1, if known.</param>
/// <param name="Bounds">Where the word is in the prepared image, in pixels.</param>
public sealed record ReviewWord(string Text, double? Confidence, OcrBoundingBox Bounds);
