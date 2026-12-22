using Bindery.Core.Imaging;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>
/// Returns a fixed detection and records which images it was asked to analyse.
/// </summary>
internal sealed class FakeGutterDetector : IGutterDetector
{
    public GutterDetection Result { get; set; } = new(0.48, 0.7);

    /// <summary>If set, detection throws it.</summary>
    public Exception? Failure { get; set; }

    public List<string> AnalysedImages { get; } = [];

    public Task<GutterDetection> DetectAsync(string imagePath, CancellationToken cancellationToken = default)
    {
        AnalysedImages.Add(imagePath);

        return Failure is null ? Task.FromResult(Result) : Task.FromException<GutterDetection>(Failure);
    }
}
