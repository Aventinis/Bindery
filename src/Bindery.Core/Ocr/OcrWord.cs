namespace Bindery.Core.Ocr;

/// <summary>
/// A recognized word.
/// </summary>
/// <param name="Text">The word as recognized, including attached punctuation.</param>
/// <param name="Bounds">Position in the image.</param>
/// <param name="Confidence">Confidence between 0 and 1, if the engine reports one.</param>
public sealed record OcrWord(string Text, OcrBoundingBox Bounds, double? Confidence);
