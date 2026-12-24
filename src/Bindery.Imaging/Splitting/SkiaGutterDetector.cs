using Bindery.Core.Imaging;
using Bindery.Imaging.Analysis;
using Bindery.Imaging.Decoding;

namespace Bindery.Imaging.Splitting;

/// <inheritdoc cref="IGutterDetector"/>
internal sealed class SkiaGutterDetector : IGutterDetector
{
    /// <summary>
    /// Shortest longer edge of the image the analysis runs on: enough to keep the crease of the fold (a few
    /// pixels wide) and small print visible in a photo of a whole double page. Photos are decoded at the
    /// reduction that comes closest from above (1632 px for a 3264 px photo), without resampling.
    /// </summary>
    internal const int AnalysisMinEdge = 1600;

    public Task<GutterDetection> DetectAsync(string imagePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(imagePath);

        // Decoding and analysis are CPU-bound; keep them off the caller's (possibly UI) thread.
        return Task.Run(() => Detect(imagePath, cancellationToken), cancellationToken);
    }

    private static GutterDetection Detect(string imagePath, CancellationToken cancellationToken)
    {
        LuminanceImage luminance;

        using (var upright = ImageDecoder.DecodeUprightReduced(imagePath, AnalysisMinEdge, cancellationToken))
        {
            luminance = LuminanceImage.FromBitmap(upright);
        }

        cancellationToken.ThrowIfCancellationRequested();

        if (luminance.Width < 8 || luminance.Height < 8)
        {
            return new GutterDetection(0.5, 0);
        }

        return GutterAnalysis.Find(GutterProfiles.Measure(luminance));
    }
}
