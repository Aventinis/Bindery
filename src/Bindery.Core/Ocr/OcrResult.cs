namespace Bindery.Core.Ocr;

/// <summary>
/// Everything an engine recognized on one page image.
/// </summary>
/// <param name="ImageWidth">Width of the analyzed image in pixels.</param>
/// <param name="ImageHeight">Height of the analyzed image in pixels.</param>
/// <param name="Blocks">Recognized blocks in the order reported by the engine.</param>
public sealed record OcrResult(int ImageWidth, int ImageHeight, IReadOnlyList<OcrBlock> Blocks)
{
    /// <summary>A result without any text, e.g. for a blank page.</summary>
    public static OcrResult Empty(int imageWidth, int imageHeight) => new(imageWidth, imageHeight, []);

    /// <summary>Lines joined with line breaks, blocks separated by a blank line.</summary>
    public string Text => string.Join("\n\n", Blocks.Where(block => block.Lines.Count > 0).Select(block => block.Text));

    /// <summary>Mean confidence over all words that report one, or <see langword="null"/>.</summary>
    public double? AverageWordConfidence
    {
        get
        {
            var confidences = Blocks
                .SelectMany(block => block.Lines)
                .SelectMany(line => line.Words)
                .Select(word => word.Confidence)
                .OfType<double>()
                .ToList();

            return confidences.Count == 0 ? null : confidences.Average();
        }
    }
}
