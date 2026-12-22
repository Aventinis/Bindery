using SkiaSharp;

namespace Bindery.Imaging.Thumbnails;

/// <summary>
/// Maps the pixels of an image as stored to the upright image described by its EXIF orientation.
/// </summary>
/// <param name="Matrix">Transformation from stored to upright pixel coordinates.</param>
/// <param name="Width">Width of the upright image.</param>
/// <param name="Height">Height of the upright image.</param>
internal readonly record struct OrientationTransform(SKMatrix Matrix, int Width, int Height)
{
    /// <summary>
    /// Returns the transformation for an image of <paramref name="width"/> × <paramref name="height"/>
    /// stored pixels with the given EXIF origin.
    /// </summary>
    public static OrientationTransform For(SKEncodedOrigin origin, int width, int height)
    {
        // Matrix columns: scaleX, skewX, transX, skewY, scaleY, transY (affine, no perspective).
        return origin switch
        {
            SKEncodedOrigin.TopRight => Create(-1, 0, width, 0, 1, 0, width, height),
            SKEncodedOrigin.BottomRight => Create(-1, 0, width, 0, -1, height, width, height),
            SKEncodedOrigin.BottomLeft => Create(1, 0, 0, 0, -1, height, width, height),
            SKEncodedOrigin.LeftTop => Create(0, 1, 0, 1, 0, 0, height, width),
            SKEncodedOrigin.RightTop => Create(0, -1, height, 1, 0, 0, height, width),
            SKEncodedOrigin.RightBottom => Create(0, -1, height, -1, 0, width, height, width),
            SKEncodedOrigin.LeftBottom => Create(0, 1, 0, -1, 0, width, height, width),
            _ => new OrientationTransform(SKMatrix.Identity, width, height),
        };
    }

    private static OrientationTransform Create(
        float scaleX,
        float skewX,
        float translateX,
        float skewY,
        float scaleY,
        float translateY,
        int width,
        int height)
    {
        var matrix = new SKMatrix(scaleX, skewX, translateX, skewY, scaleY, translateY, 0, 0, 1);

        return new OrientationTransform(matrix, width, height);
    }
}
