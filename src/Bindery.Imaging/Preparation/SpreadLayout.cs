using SkiaSharp;

namespace Bindery.Imaging.Preparation;

/// <summary>
/// How the two halves of a picture across a double page (#102) are joined: each page keeps its own straightening, its
/// half is widened to the fold – the strip the prepared pages leave out – and both are placed side by side so that the
/// fold's middle point meets, at the same scale. Each half is drawn only within its own height, so text beside the
/// shorter half stays out of the picture.
/// </summary>
/// <param name="Size">The joined picture's size in pixels.</param>
/// <param name="Scale">Pixels of the joined picture per pixel of the full photo (at most 1).</param>
/// <param name="Left">The left page's part.</param>
/// <param name="Right">The right page's part.</param>
internal sealed record SpreadLayout(SKSizeI Size, double Scale, SpreadStrip Left, SpreadStrip Right)
{
    /// <summary>
    /// Lays out the picture whose halves are <paramref name="left"/> and <paramref name="right"/>, joined at the fold
    /// <paramref name="foldX"/> (full pixels of the upright photo), with its longer edge at most
    /// <paramref name="maxLongEdge"/> pixels (never enlarged).
    /// </summary>
    /// <exception cref="InvalidDataException">A half lies on the far side of the fold.</exception>
    public static SpreadLayout Create(SpreadHalf left, SpreadHalf right, float foldX, int maxLongEdge)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxLongEdge);

        var leftRegion = left.RegionInArea();
        var rightRegion = right.RegionInArea();
        var middle = (left.ToPhoto(Centre(leftRegion)).Y + right.ToPhoto(Centre(rightRegion)).Y) / 2;
        var fold = new SKPoint(foldX, middle);
        var leftFold = left.ToArea(fold);
        var rightFold = right.ToArea(fold);
        var leftStrip = new SKRect(leftRegion.Left, leftRegion.Top, leftFold.X, leftRegion.Bottom);
        var rightStrip = new SKRect(rightFold.X, rightRegion.Top, rightRegion.Right, rightRegion.Bottom);

        if (leftStrip.Width <= 0 || rightStrip.Width <= 0 || leftStrip.Height <= 0 || rightStrip.Height <= 0)
        {
            throw new InvalidDataException("The halves of the picture do not meet at the fold.");
        }

        // Full photo pixels around the fold's middle point: both pages meet there.
        var leftToFull = AroundFold(leftFold, left.FullPerAnalysed);
        var rightToFull = AroundFold(rightFold, right.FullPerAnalysed);
        var bounds = SKRect.Union(leftToFull.MapRect(leftStrip), rightToFull.MapRect(rightStrip));
        var scale = Math.Min(1.0, maxLongEdge / Math.Max(bounds.Width, bounds.Height));
        var size = new SKSizeI(
            Math.Max(1, (int)Math.Round(bounds.Width * scale)),
            Math.Max(1, (int)Math.Round(bounds.Height * scale)));
        var toOutput = SKMatrix.CreateTranslation(-bounds.Left, -bounds.Top)
            .PostConcat(SKMatrix.CreateScale((float)scale, (float)scale));

        return new SpreadLayout(
            size,
            scale,
            Strip(leftStrip, leftToFull.PostConcat(toOutput)),
            Strip(rightStrip, rightToFull.PostConcat(toOutput)));
    }

    private static SKPoint Centre(SKRect rect)
    {
        return new SKPoint(rect.MidX, rect.MidY);
    }

    private static SKMatrix AroundFold(SKPoint fold, float fullPerAnalysed)
    {
        return SKMatrix.CreateTranslation(-fold.X, -fold.Y)
            .PostConcat(SKMatrix.CreateScale(fullPerAnalysed, fullPerAnalysed));
    }

    private static SpreadStrip Strip(SKRect inArea, SKMatrix areaToOutput)
    {
        return new SpreadStrip(inArea, areaToOutput, areaToOutput.MapRect(inArea));
    }
}
