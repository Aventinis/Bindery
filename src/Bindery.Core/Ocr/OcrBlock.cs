namespace Bindery.Core.Ocr;

/// <summary>
/// A block of text such as a paragraph, heading or page number.
/// </summary>
/// <param name="Bounds">Position in the image.</param>
/// <param name="Lines">The lines of the block in reading order.</param>
public sealed record OcrBlock(OcrBoundingBox Bounds, IReadOnlyList<OcrLine> Lines)
{
    /// <summary>The lines joined with line breaks.</summary>
    public string Text => string.Join('\n', Lines.Select(line => line.Text));
}
