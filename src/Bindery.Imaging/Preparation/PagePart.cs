using SkiaSharp;

namespace Bindery.Imaging.Preparation;

/// <summary>
/// A decoded part of a page: the upright <see cref="Bitmap"/> and the part of the page it covers, as
/// fractions of the page's width and height.
/// </summary>
internal sealed class PagePart(SKBitmap bitmap, SKRect covered) : IDisposable
{
    public SKBitmap Bitmap { get; } = bitmap;

    public SKRect Covered { get; } = covered;

    public void Dispose()
    {
        Bitmap.Dispose();
    }
}
