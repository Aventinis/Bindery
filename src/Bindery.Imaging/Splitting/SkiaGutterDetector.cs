using Bindery.Core.Imaging;
using Bindery.Imaging.Analysis;
using Bindery.Imaging.Decoding;

namespace Bindery.Imaging.Splitting;

/// <inheritdoc cref="IGutterDetector"/>
internal sealed class SkiaGutterDetector : IGutterDetector
{
    /// <summary>Longer edge of the image the analysis runs on; enough to place the line within 0.1 %.</summary>
    internal const int AnalysisMaxEdge = 1024;

    public Task<GutterDetection> DetectAsync(string imagePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(imagePath);

        // Decoding and analysis are CPU-bound; keep them off the caller's (possibly UI) thread.
        return Task.Run(() => Detect(imagePath, cancellationToken), cancellationToken);
    }

    private static GutterDetection Detect(string imagePath, CancellationToken cancellationToken)
    {
        LuminanceImage luminance;

        using (var upright = ImageDecoder.DecodeUpright(imagePath, AnalysisMaxEdge, cancellationToken))
        {
            luminance = LuminanceImage.FromBitmap(upright);
        }

        cancellationToken.ThrowIfCancellationRequested();

        if (luminance.Width < 8 || luminance.Height < 8)
        {
            return new GutterDetection(0.5, 0);
        }

        return GutterAnalysis.Find(ColumnProfiles.Measure(luminance));
    }
}
