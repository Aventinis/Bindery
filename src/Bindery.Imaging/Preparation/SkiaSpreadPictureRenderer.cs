using Bindery.Core.Imaging;
using Bindery.Core.Models;
using SkiaSharp;

namespace Bindery.Imaging.Preparation;

/// <inheritdoc cref="ISpreadPictureRenderer"/>
/// <remarks>
/// Each page is analysed like for its prepared page (<see cref="SkiaPagePreparer.Analyze"/>), so both halves are
/// straightened and placed the way the picture finder saw them; <see cref="SpreadLayout"/> joins them. Then the part of
/// each page under its half is decoded, as sharp as the picture's size allows, drawn and released before the other
/// page is decoded: only the joined picture, at most <see cref="PagePreparationOptions.MaxLongEdge"/> long, and one
/// decoded part exist at a time.
/// </remarks>
internal sealed class SkiaSpreadPictureRenderer : ISpreadPictureRenderer
{
    private const int JpegQuality = 90;

    public Task<PixelSize> RenderAsync(SpreadPictureRequest request, Stream destination, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.ImagePath);
        ArgumentNullException.ThrowIfNull(request.Options);

        // Decoding and drawing are CPU-bound; keep them off the caller's (possibly UI) thread.
        return Task.Run(() => Render(request, destination, cancellationToken), cancellationToken);
    }

    private static PixelSize Render(SpreadPictureRequest request, Stream destination, CancellationToken cancellationToken)
    {
        var foldX = PageRegionDecoder.MeasurePage(request.ImagePath, PageSide.Left, request.SplitX).Width;
        var left = Analyze(request, PageSide.Left, request.LeftRegion, 0, cancellationToken);
        var right = Analyze(request, PageSide.Right, request.RightRegion, foldX, cancellationToken);
        var layout = SpreadLayout.Create(left.Half, right.Half, foldX, request.Options.MaxLongEdge);
        var output = new SKBitmap(new SKImageInfo(layout.Size.Width, layout.Size.Height, SKColorType.Rgba8888, SKAlphaType.Premul));

        try
        {
            using (var canvas = new SKCanvas(output))
            {
                canvas.Clear(Between(left.Paper, right.Paper));
                Draw(canvas, request, left, layout.Left, layout.Scale, cancellationToken);
                Draw(canvas, request, right, layout.Right, layout.Scale, cancellationToken);
            }

            if (request.Options.Grayscale)
            {
                output = PageStraightener.ToGray(output);
            }

            if (!output.Encode(destination, SKEncodedImageFormat.Jpeg, JpegQuality))
            {
                throw new InvalidOperationException("Encoding the picture failed.");
            }

            return new PixelSize(output.Width, output.Height);
        }
        finally
        {
            output.Dispose();
        }
    }

    /// <summary>Analyses one page on a small copy, as the preparation of the page does.</summary>
    private static SpreadPage Analyze(
        SpreadPictureRequest request,
        PageSide side,
        PictureRegion region,
        float offsetX,
        CancellationToken cancellationToken)
    {
        var page = new PagePreparationRequest(request.ImagePath, side, request.SplitX, request.Options);
        var (analysis, analysedSize) = SkiaPagePreparer.Analyze(page, cancellationToken);
        var fullPage = PageRegionDecoder.MeasurePage(request.ImagePath, side, request.SplitX);
        var fullPerAnalysed = fullPage.Width / analysedSize.Width;

        return new SpreadPage(side, new SpreadHalf(analysis.Area, fullPerAnalysed, offsetX, region), analysedSize, analysis.Paper);
    }

    /// <summary>Decodes the part of the page under its strip and draws it into the strip only.</summary>
    private static void Draw(
        SKCanvas canvas,
        SpreadPictureRequest request,
        SpreadPage page,
        SpreadStrip strip,
        double scale,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var area = page.Half.Area;
        using var decoded = PageRegionDecoder.DecodePart(
            request.ImagePath,
            page.Side,
            request.SplitX,
            PartOfPage(area, strip.InArea, page.AnalysedSize),
            scale,
            cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        var matrix = SkiaPagePreparer.PartToAnalysed(decoded, page.AnalysedSize)
            .PostConcat(area.ToAreaMatrix())
            .PostConcat(strip.AreaToOutput);

        canvas.Save();
        canvas.ClipRect(strip.InOutput);
        PageStraightener.Draw(canvas, decoded.Bitmap, matrix);
        canvas.Restore();
    }

    /// <summary>The upright rectangle of the page, in fractions of it, that holds a rectangle of the area.</summary>
    private static SKRect PartOfPage(PageArea area, SKRect inArea, SKSizeI analysedSize)
    {
        SKPoint[] corners =
        [
            area.FromArea(new SKPoint(inArea.Left, inArea.Top)),
            area.FromArea(new SKPoint(inArea.Right, inArea.Top)),
            area.FromArea(new SKPoint(inArea.Right, inArea.Bottom)),
            area.FromArea(new SKPoint(inArea.Left, inArea.Bottom)),
        ];

        return new SKRect(
            corners.Min(corner => corner.X) / analysedSize.Width,
            corners.Min(corner => corner.Y) / analysedSize.Height,
            corners.Max(corner => corner.X) / analysedSize.Width,
            corners.Max(corner => corner.Y) / analysedSize.Height);
    }

    private static SKColor Between(SKColor first, SKColor second)
    {
        return new SKColor(
            (byte)((first.Red + second.Red) / 2),
            (byte)((first.Green + second.Green) / 2),
            (byte)((first.Blue + second.Blue) / 2));
    }

    /// <summary>One page of the picture with what its analysis found.</summary>
    private readonly record struct SpreadPage(PageSide Side, SpreadHalf Half, SKSizeI AnalysedSize, SKColor Paper);
}
