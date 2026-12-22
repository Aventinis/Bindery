namespace Bindery.Core.Ocr;

/// <summary>
/// Recognizes text in a page image. Implementations run fully on the device.
/// </summary>
public interface IOcrEngine
{
    /// <summary>Short, stable name of the engine, e.g. <c>mlkit</c>; used in logs and benchmarks.</summary>
    string Name { get; }

    /// <summary>
    /// Recognizes the text in the image at <paramref name="imagePath"/>. The image is expected to be upright;
    /// the engine loads it itself so that callers never hold the full image in memory.
    /// </summary>
    Task<OcrResult> RecognizeAsync(string imagePath, OcrOptions options, CancellationToken cancellationToken = default);
}
