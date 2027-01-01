using System.Diagnostics;
using Bindery.Core.Imaging;
using SkiaSharp;

namespace Bindery.Imaging.Preparation;

/// <inheritdoc cref="IPagePreparer"/>
/// <remarks>
/// Works in two passes: a small copy of the page shows where the paper is and how the lines slant; then only
/// the part of the photo that becomes the page is decoded, as sharp as the page's size allows, and drawn
/// turned and cut in one step. The size limit therefore applies to the page, not to the half photo – or, with a
/// region of the page, to that region, which is cut from the page drawn at the matching size.
/// </remarks>
internal sealed class SkiaPagePreparer : IPagePreparer
{
    /// <summary>The page area and the slant are measured on a copy this large; enough for lines of text.</summary>
    internal const int AnalysisMaxEdge = 1000;

    private const int JpegQuality = 90;

    private static readonly PictureRegion _wholePage = new(0, 0, 1, 1);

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

    /// <summary>Analyses the page of <paramref name="request"/> on a small copy; returns the copy's size too.</summary>
    internal static (PageAnalysis Analysis, SKSizeI Size) Analyze(PagePreparationRequest request, CancellationToken cancellationToken)
    {
        using var small = PageRegionDecoder.Decode(
            request.ImagePath,
            request.Side,
            request.SplitX,
            AnalysisMaxEdge,
            cancellationToken);

        return (PageAnalyzer.Analyze(small, request.Options), small.Info.Size);
    }

    private static PreparedPage Prepare(PagePreparationRequest request, Stream destination, CancellationToken cancellationToken)
    {
        var started = Stopwatch.GetTimestamp();
        var (analysis, analysedSize) = Analyze(request, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        using var prepared = Render(request, analysis, analysedSize, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        if (!prepared.Encode(destination, SKEncodedImageFormat.Jpeg, JpegQuality))
        {
            throw new InvalidOperationException("Encoding the prepared page failed.");
        }

        var skew = analysis.Skew;

        return new PreparedPage(
            new PixelSize(prepared.Width, prepared.Height),
            skew.IsReliable ? skew.Degrees : 0,
            skew.IsReliable,
            (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds);
    }

    /// <summary>Decodes the part of the photo under the page area and draws the prepared page from it.</summary>
    private static SKBitmap Render(
        PagePreparationRequest request,
        PageAnalysis analysis,
        SKSizeI analysedSize,
        CancellationToken cancellationToken)
    {
        var area = analysis.Area;
        var region = Within(request.Options.Region ?? _wholePage);
        var fullPage = PageRegionDecoder.MeasurePage(request.ImagePath, request.Side, request.SplitX);
        var fullPerAnalysed = fullPage.Width / analysedSize.Width;
        var pageWidth = area.Size.Width * fullPerAnalysed;
        var pageHeight = area.Size.Height * fullPerAnalysed;
        var longEdge = Math.Max(pageWidth * region.Width, pageHeight * region.Height);
        var scale = Math.Min(1.0, request.Options.MaxLongEdge / longEdge);
        var page = new SKSizeI(
            Math.Max(1, (int)Math.Round(pageWidth * scale)),
            Math.Max(1, (int)Math.Round(pageHeight * scale)));
        var output = new SKSizeI(
            Math.Max(1, (int)Math.Round(page.Width * region.Width)),
            Math.Max(1, (int)Math.Round(page.Height * region.Height)));

        var bounds = area.Bounds();
        var part = new SKRect(
            bounds.Left / analysedSize.Width,
            bounds.Top / analysedSize.Height,
            bounds.Right / analysedSize.Width,
            bounds.Bottom / analysedSize.Height);

        using var decoded = PageRegionDecoder.DecodePart(
            request.ImagePath,
            request.Side,
            request.SplitX,
            part,
            scale,
            cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        var cut = SKMatrix.CreateTranslation((float)(-region.Left * page.Width), (float)(-region.Top * page.Height));
        var matrix = PartToAnalysed(decoded, analysedSize).PostConcat(area.ToOutput(page)).PostConcat(cut);

        return PageStraightener.Render(decoded.Bitmap, matrix, output, analysis.Paper, request.Options.Grayscale);
    }

    /// <summary>The region limited to the page, at least a tiny part of it.</summary>
    private static PictureRegion Within(PictureRegion region)
    {
        var left = Math.Clamp(region.Left, 0, 1);
        var top = Math.Clamp(region.Top, 0, 1);
        var right = Math.Clamp(region.Right, left, 1);
        var bottom = Math.Clamp(region.Bottom, top, 1);

        return new PictureRegion(left, top, Math.Max(right - left, 0.001), Math.Max(bottom - top, 0.001));
    }

    /// <summary>The transformation from the decoded part's pixels to the pixels of the analysed copy.</summary>
    internal static SKMatrix PartToAnalysed(PagePart part, SKSizeI analysedSize)
    {
        var covered = part.Covered;
        var scaleX = covered.Width * analysedSize.Width / part.Bitmap.Width;
        var scaleY = covered.Height * analysedSize.Height / part.Bitmap.Height;
        var matrix = SKMatrix.CreateScale(scaleX, scaleY);

        return matrix.PostConcat(SKMatrix.CreateTranslation(covered.Left * analysedSize.Width, covered.Top * analysedSize.Height));
    }
}
