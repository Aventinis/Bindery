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

    /// <summary>How long detection takes; zero by default.</summary>
    public TimeSpan Delay { get; set; }

    public List<string> AnalysedImages { get; } = [];

    public async Task<GutterDetection> DetectAsync(string imagePath, CancellationToken cancellationToken = default)
    {
        lock (AnalysedImages)
        {
            AnalysedImages.Add(imagePath);
        }

        if (Delay > TimeSpan.Zero)
        {
            await Task.Delay(Delay, cancellationToken);
        }

        return Failure is null ? Result : throw Failure;
    }
}
