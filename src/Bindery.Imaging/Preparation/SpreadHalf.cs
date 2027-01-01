using Bindery.Core.Imaging;
using SkiaSharp;

namespace Bindery.Imaging.Preparation;

/// <summary>
/// One page of a picture across a double page (#102): where the page's analysis put its prepared page, and the half of
/// the picture on it.
/// </summary>
/// <param name="Area">The prepared page's area, in pixels of the page's analysed copy.</param>
/// <param name="FullPerAnalysed">Pixels of the full photo per pixel of the analysed copy.</param>
/// <param name="OffsetX">Where the page begins in the upright photo, in full pixels (0 for the left page).</param>
/// <param name="Region">The half of the picture, in fractions of the prepared page.</param>
internal readonly record struct SpreadHalf(PageArea Area, float FullPerAnalysed, float OffsetX, PictureRegion Region)
{
    /// <summary>Maps a point of the upright photo (full pixels) into the area.</summary>
    public SKPoint ToArea(SKPoint photo)
    {
        return Area.ToArea(new SKPoint((photo.X - OffsetX) / FullPerAnalysed, photo.Y / FullPerAnalysed));
    }

    /// <summary>Maps a point of the area back into the upright photo (full pixels).</summary>
    public SKPoint ToPhoto(SKPoint area)
    {
        var analysed = Area.FromArea(area);

        return new SKPoint((analysed.X * FullPerAnalysed) + OffsetX, analysed.Y * FullPerAnalysed);
    }

    /// <summary>The half of the picture in area pixels, limited to the prepared page.</summary>
    public SKRect RegionInArea()
    {
        var size = Area.Size;

        return new SKRect(
            (float)(Math.Clamp(Region.Left, 0, 1) * size.Width),
            (float)(Math.Clamp(Region.Top, 0, 1) * size.Height),
            (float)(Math.Clamp(Region.Right, 0, 1) * size.Width),
            (float)(Math.Clamp(Region.Bottom, 0, 1) * size.Height));
    }
}
