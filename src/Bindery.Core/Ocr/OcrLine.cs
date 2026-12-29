namespace Bindery.Core.Ocr;

/// <summary>
/// A recognized line of text.
/// </summary>
/// <param name="Text">The line as recognized.</param>
/// <param name="Bounds">Position in the image.</param>
/// <param name="Confidence">Confidence between 0 and 1, if the engine reports one.</param>
/// <param name="Words">The words of the line in reading order.</param>
public sealed record OcrLine(string Text, OcrBoundingBox Bounds, double? Confidence, IReadOnlyList<OcrWord> Words);
