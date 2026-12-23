using Bindery.Core.Ocr;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>
/// Recognizes a fixed text and records the images it was given.
/// </summary>
internal sealed class FakeOcrEngine : IOcrEngine
{
    public string Name => "fake";

    public List<(string ImagePath, OcrOptions Options)> Calls { get; } = [];

    public Task<OcrResult> RecognizeAsync(string imagePath, OcrOptions options, CancellationToken cancellationToken = default)
    {
        Calls.Add((imagePath, options));

        return Task.FromResult(FakeProcessingStep.Result("Recognized"));
    }
}
