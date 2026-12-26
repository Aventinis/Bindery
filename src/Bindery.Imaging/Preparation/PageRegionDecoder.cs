using Bindery.Core.Models;
using Bindery.Imaging.Decoding;
using SkiaSharp;

namespace Bindery.Imaging.Preparation;

/// <summary>
/// Decodes one page of a photo, upright and scaled down, while holding at most one full-size bitmap: the
/// photo is decoded already reduced (JPEG decodes at N/8 of its size directly), the page is taken from it
/// without copying, scaled and the full bitmap released before the page is turned upright.
/// </summary>
internal static class PageRegionDecoder
{
    private const int ReductionSteps = 8;

    /// <summary>
    /// Returns the upright page with its longer edge at most <paramref name="maxLongEdge"/> pixels (never
    /// enlarged). The caller disposes the bitmap.
    /// </summary>
    /// <exception cref="FileNotFoundException">The file does not exist.</exception>
    /// <exception cref="InvalidDataException">The file is not a readable image.</exception>
    /// <exception cref="ArgumentException">A half page is requested without a split line inside the photo.</exception>
    public static SKBitmap Decode(string path, PageSide side, double? splitX, int maxLongEdge, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxLongEdge);

        using var codec = ImageDecoder.OpenCodec(path);
        var stored = codec.Info.Size;
        var orientation = OrientationTransform.For(codec.EncodedOrigin, stored.Width, stored.Height);
        var storedPage = GetStoredPageArea(orientation, side, splitX);

        var scale = Math.Min(1.0, maxLongEdge / (double)Math.Max(storedPage.Width, storedPage.Height));
        var target = new SKSizeI(
            Math.Max(1, (int)Math.Round(storedPage.Width * scale)),
            Math.Max(1, (int)Math.Round(storedPage.Height * scale)));

        SKBitmap page;

        using (var decoded = DecodeReduced(codec, scale))
        {
            cancellationToken.ThrowIfCancellationRequested();
            page = CutAndScale(decoded, storedPage, stored, target);
        }

        using (page)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return ImageDecoder.ApplyOrientation(page, codec.EncodedOrigin);
        }
    }

    /// <summary>The size of the upright page (one half of the photo, or all of it) at full resolution.</summary>
    /// <exception cref="FileNotFoundException">The file does not exist.</exception>
    /// <exception cref="InvalidDataException">The file is not a readable image.</exception>
    /// <exception cref="ArgumentException">A half page is requested without a split line inside the photo.</exception>
    public static SKSize MeasurePage(string path, PageSide side, double? splitX)
    {
        using var codec = ImageDecoder.OpenCodec(path);
        var orientation = OrientationTransform.For(codec.EncodedOrigin, codec.Info.Width, codec.Info.Height);

        return GetUprightPageArea(orientation.Width, orientation.Height, side, splitX).Size;
    }

    /// <summary>
    /// Decodes a <paramref name="part"/> of the upright page (fractions of its width and height; whatever lies
    /// outside the page is left out) at no less than <paramref name="scale"/> of the full resolution, upright.
    /// The photo is decoded at the JPEG reduction that comes closest from above, without resampling, so the
    /// caller scales only once. At most one full-size bitmap exists at a time. The caller disposes the result.
    /// </summary>
    /// <exception cref="FileNotFoundException">The file does not exist.</exception>
    /// <exception cref="InvalidDataException">The file is not a readable image or the part lies outside the page.</exception>
    /// <exception cref="ArgumentException">A half page is requested without a split line inside the photo.</exception>
    public static PagePart DecodePart(string path, PageSide side, double? splitX, SKRect part, double scale, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(scale);

        using var codec = ImageDecoder.OpenCodec(path);
        var stored = codec.Info.Size;
        var orientation = OrientationTransform.For(codec.EncodedOrigin, stored.Width, stored.Height);
        var page = GetUprightPageArea(orientation.Width, orientation.Height, side, splitX);
        var clipped = SKRect.Intersect(part, new SKRect(0, 0, 1, 1));

        if (clipped.IsEmpty)
        {
            throw new InvalidDataException("The part lies outside the page.");
        }

        var upright = new SKRect(
            page.Left + (clipped.Left * page.Width),
            page.Top + (clipped.Top * page.Height),
            page.Left + (clipped.Right * page.Width),
            page.Top + (clipped.Bottom * page.Height));
        var storedPart = ToStored(orientation, upright);

        using var decoded = DecodeReduced(codec, scale);
        cancellationToken.ThrowIfCancellationRequested();

        var factor = (float)decoded.Width / stored.Width;
        var area = Outwards(storedPart, factor);
        area.Intersect(new SKRectI(0, 0, decoded.Width, decoded.Height));

        if (area.IsEmpty)
        {
            throw new InvalidDataException("The part lies outside the image.");
        }

        using var subset = new SKBitmap();

        if (!decoded.ExtractSubset(subset, area))
        {
            throw new InvalidOperationException("Cutting out the part failed.");
        }

        var bitmap = ImageDecoder.ApplyOrientation(subset, codec.EncodedOrigin);
        var covered = orientation.Matrix.MapRect(new SKRect(area.Left / factor, area.Top / factor, area.Right / factor, area.Bottom / factor));

        return new PagePart(bitmap, new SKRect(
            (covered.Left - page.Left) / page.Width,
            (covered.Top - page.Top) / page.Height,
            (covered.Right - page.Left) / page.Width,
            (covered.Bottom - page.Top) / page.Height));
    }

    /// <summary>
    /// The page's area in stored pixel coordinates. The page is defined on the upright photo; the
    /// orientation's inverse maps it back to the stored pixels (always a rectangle for EXIF orientations).
    /// </summary>
    internal static SKRect GetStoredPageArea(OrientationTransform orientation, PageSide side, double? splitX)
    {
        return ToStored(orientation, GetUprightPageArea(orientation.Width, orientation.Height, side, splitX));
    }

    /// <summary>Maps a rectangle of the upright photo back to the stored pixels (a rectangle for EXIF orientations).</summary>
    private static SKRect ToStored(OrientationTransform orientation, SKRect upright)
    {
        if (!orientation.Matrix.TryInvert(out var inverse))
        {
            throw new InvalidOperationException("The orientation cannot be inverted.");
        }

        return inverse.MapRect(upright);
    }

    /// <summary>Scales a rectangle and rounds it outwards to whole pixels, so no pixel of it is lost.</summary>
    private static SKRectI Outwards(SKRect rect, float factor)
    {
        return new SKRectI(
            (int)Math.Floor(rect.Left * factor),
            (int)Math.Floor(rect.Top * factor),
            (int)Math.Ceiling(rect.Right * factor),
            (int)Math.Ceiling(rect.Bottom * factor));
    }

    private static SKRect GetUprightPageArea(int width, int height, PageSide side, double? splitX)
    {
        if (side == PageSide.Single)
        {
            return new SKRect(0, 0, width, height);
        }

        if (splitX is not (> 0 and < 1))
        {
            throw new ArgumentException("A half page needs a split line inside the photo.", nameof(splitX));
        }

        var split = (float)(splitX.Value * width);

        return side switch
        {
            PageSide.Left => new SKRect(0, 0, split, height),
            PageSide.Right => new SKRect(split, 0, width, height),
            _ => throw new ArgumentOutOfRangeException(nameof(side), side, "Unknown page side."),
        };
    }

    /// <summary>
    /// The size to decode the photo at: the smallest built-in reduction that is not below
    /// <paramref name="scale"/>, or the full size.
    /// </summary>
    internal static SKSizeI GetDecodeSize(SKCodec codec, double scale)
    {
        var full = codec.Info.Size;

        // JPEG decodes at n/8 of its size; the codec rounds a requested scale down to the next step.
        for (var eighths = 1; eighths < ReductionSteps; eighths++)
        {
            var size = codec.GetScaledDimensions(eighths / (float)ReductionSteps);

            // Never decode below the target size: scaling up afterwards would lose detail.
            if (size.Width >= full.Width * scale && size.Height >= full.Height * scale)
            {
                return size;
            }
        }

        return full;
    }

    private static SKBitmap DecodeReduced(SKCodec codec, double scale)
    {
        var size = GetDecodeSize(codec, scale);
        var info = new SKImageInfo(size.Width, size.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
        var bitmap = new SKBitmap(info);
        var result = codec.GetPixels(info, bitmap.GetPixels());

        if (result is not (SKCodecResult.Success or SKCodecResult.IncompleteInput))
        {
            bitmap.Dispose();
            throw new InvalidDataException($"Decoding the image failed: {result}.");
        }

        return bitmap;
    }

    private static SKBitmap CutAndScale(SKBitmap decoded, SKRect storedPage, SKSizeI stored, SKSizeI target)
    {
        var factor = (float)decoded.Width / stored.Width;
        var area = SKRectI.Round(new SKRect(
            storedPage.Left * factor,
            storedPage.Top * factor,
            storedPage.Right * factor,
            storedPage.Bottom * factor));
        area.Intersect(new SKRectI(0, 0, decoded.Width, decoded.Height));

        if (area.IsEmpty)
        {
            throw new InvalidDataException("The page lies outside the image.");
        }

        // The subset shares the decoded pixels, so no copy of the page exists before scaling.
        using var subset = new SKBitmap();

        if (!decoded.ExtractSubset(subset, area))
        {
            throw new InvalidOperationException("Cutting out the page failed.");
        }

        return ImageDecoder.Resize(subset, target);
    }
}
