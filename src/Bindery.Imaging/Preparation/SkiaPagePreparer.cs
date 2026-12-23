using System.Diagnostics;
using Bindery.Core.Imaging;
using Bindery.Imaging.Analysis;
using Bindery.Imaging.Decoding;
using SkiaSharp;

namespace Bindery.Imaging.Preparation;

/// <inheritdoc cref="IPagePreparer"/>
internal sealed class SkiaPagePreparer : IPagePreparer
{
    /// <summary>The page area and the slant are measured on a copy this large; enough for lines of text.</summary>
    private const int AnalysisMaxEdge = 1000;

    /// <summary>The page area is shrunk by this share on every side, to drop the paper's edge.</summary>
    private const double CropInset = 0.01;

    private const int JpegQuality = 90;

    public Task<PreparedPage> PrepareAsync(
        PagePreparationRequest request,
        Stream destination,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.ImagePath);
        ArgumentNullException.ThrowIfNull(request.Options);

        // Decoding and analysis are CPU-bound; keep them off the caller's (possibly UI) thread.
        return Task.Run(() => Prepare(request, destination, cancellationToken), cancellationToken);
    }

    private static PreparedPage Prepare(PagePreparationRequest request, Stream destination, CancellationToken cancellationToken)
    {
        var started = Stopwatch.GetTimestamp();
        var options = request.Options;

        using var page = PageRegionDecoder.Decode(
            request.ImagePath,
            request.Side,
            request.SplitX,
            options.MaxLongEdge,
            cancellationToken);

        var analysis = Analyze(page, options);
        cancellationToken.ThrowIfCancellationRequested();

        var degrees = analysis.Skew.IsReliable ? analysis.Skew.Degrees : 0;

        using var prepared = PageStraightener.Render(page, analysis.Area, degrees, analysis.Paper, options.Grayscale);
        cancellationToken.ThrowIfCancellationRequested();

        if (!prepared.Encode(destination, SKEncodedImageFormat.Jpeg, JpegQuality))
        {
            throw new InvalidOperationException("Encoding the prepared page failed.");
        }

        return new PreparedPage(
            new PixelSize(prepared.Width, prepared.Height),
            degrees,
            analysis.Skew.IsReliable,
            (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds);
    }

    /// <summary>Finds the page area, the slant and the paper colour on a small copy, in the page's pixels.</summary>
    private static PageAnalysis Analyze(SKBitmap page, PagePreparationOptions options)
    {
        LuminanceImage luminance;

        using (var small = ResizeForAnalysis(page))
        {
            luminance = LuminanceImage.FromBitmap(small);
        }

        var ink = InkMask.Create(luminance);
        var whole = new SKRectI(0, 0, luminance.Width, luminance.Height);
        var area = options.CropToPage ? PageAreaFinder.Find(luminance) : whole;
        var skew = options.Deskew ? SkewEstimator.Estimate(ink, area) : SkewEstimate.None;
        var paper = PaperColour(luminance, ink, area);

        var factor = (float)page.Width / luminance.Width;
        var pageArea = ToPagePixels(area, factor, page, options.CropToPage ? CropInset : 0);

        return new PageAnalysis(pageArea, skew, paper);
    }

    /// <summary>
    /// A small copy for measuring. The page is at most about twice the size, so plain linear filtering keeps
    /// thin strokes without the cost of building mipmaps.
    /// </summary>
    private static SKBitmap ResizeForAnalysis(SKBitmap page)
    {
        var target = ImageDecoder.GetTargetSize(page.Info.Size, AnalysisMaxEdge);
        var info = new SKImageInfo(target.Width, target.Height, page.ColorType, page.AlphaType);

        return page.Resize(info, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None))
            ?? throw new InvalidOperationException("Scaling the page for analysis failed.");
    }

    private static SKRectI ToPagePixels(SKRectI area, float factor, SKBitmap page, double inset)
    {
        var dx = (float)(area.Width * inset);
        var dy = (float)(area.Height * inset);
        var scaled = SKRectI.Round(new SKRect(
            (area.Left + dx) * factor,
            (area.Top + dy) * factor,
            (area.Right - dx) * factor,
            (area.Bottom - dy) * factor));
        scaled.Intersect(new SKRectI(0, 0, page.Width, page.Height));

        return scaled.IsEmpty ? new SKRectI(0, 0, page.Width, page.Height) : scaled;
    }

    /// <summary>The average brightness of the paper (everything but ink) as a gray colour.</summary>
    private static SKColor PaperColour(LuminanceImage image, InkMask ink, SKRectI area)
    {
        var sum = 0.0;
        var count = 0;

        for (var y = area.Top; y < area.Bottom; y++)
        {
            for (var x = area.Left; x < area.Right; x++)
            {
                if (!ink[x, y])
                {
                    sum += image[x, y];
                    count++;
                }
            }
        }

        var level = (byte)Math.Clamp(count == 0 ? 255 : Math.Round(sum / count), 0, 255);

        return new SKColor(level, level, level);
    }

    private readonly record struct PageAnalysis(SKRectI Area, SkewEstimate Skew, SKColor Paper);
}
