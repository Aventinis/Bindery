namespace Bindery.App.Features.Split;

/// <summary>
/// Where an image shown with <see cref="Aspect.AspectFit"/> lands inside its view.
/// </summary>
public static class AspectFit
{
    /// <summary>
    /// Returns the area an image with the given width-to-height ratio occupies when it is scaled to fit
    /// <paramref name="viewWidth"/> × <paramref name="viewHeight"/> and centred, or <see cref="Rect.Zero"/>
    /// if nothing is shown yet.
    /// </summary>
    public static Rect GetImageArea(double imageAspect, double viewWidth, double viewHeight)
    {
        if (imageAspect <= 0 || viewWidth <= 0 || viewHeight <= 0)
        {
            return Rect.Zero;
        }

        var width = viewWidth;
        var height = viewWidth / imageAspect;

        if (height > viewHeight)
        {
            height = viewHeight;
            width = viewHeight * imageAspect;
        }

        return new Rect((viewWidth - width) / 2, (viewHeight - height) / 2, width, height);
    }
}
