using Bindery.Core.Imaging;
using Bindery.Imaging.Analysis;
using Bindery.Imaging.Decoding;
using Bindery.Imaging.Splitting;

namespace Bindery.Imaging.Sharpness;

/// <inheritdoc cref="ISharpnessMeter"/>
internal sealed class SkiaSharpnessMeter : ISharpnessMeter
{
    public Task<IReadOnlyList<PartSharpness>> MeasureAsync(
        string imagePath,
        IReadOnlyList<HorizontalRange> parts,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(imagePath);
        ArgumentNullException.ThrowIfNull(parts);

        // Decoding and measuring are CPU-bound; keep them off the caller's (possibly UI) thread.
        return Task.Run(() => Measure(imagePath, parts, cancellationToken), cancellationToken);
    }

    private static IReadOnlyList<PartSharpness> Measure(
        string imagePath,
        IReadOnlyList<HorizontalRange> parts,
        CancellationToken cancellationToken)
    {
        LuminanceImage luminance;

        // The same reduction as the gutter detection: small print stays a few pixels high, and blur that hurts
        // text recognition still widens its edges clearly.
        using (var upright = ImageDecoder.DecodeUprightReduced(imagePath, SkiaGutterDetector.AnalysisMinEdge, cancellationToken))
        {
            luminance = LuminanceImage.FromBitmap(upright);
        }

        var results = new List<PartSharpness>(parts.Count);

        foreach (var part in parts)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var left = (int)Math.Round(part.Left * luminance.Width);
            var right = (int)Math.Round(part.Right * luminance.Width);
            results.Add(new PartSharpness(EdgeWidths.Measure(luminance, left, right)));
        }

        return results;
    }
}
