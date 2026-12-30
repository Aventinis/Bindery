namespace Bindery.App.Controls;

/// <summary>
/// Draws the frames of a <see cref="ZoomImage"/> over its image: the image is fitted into the view (its whole
/// picture visible, centred), so a pixel of the image maps to the same spot the image shows it at.
/// </summary>
internal sealed class ImageMarkDrawable : IDrawable
{
    private const float StrokeWidth = 2;
    private const float SelectedStrokeWidth = 3.5f;
    private const float SelectedFillAlpha = 0.25f;

    public IReadOnlyList<ImageMark> Marks { get; set; } = [];

    public Size ImagePixelSize { get; set; }

    /// <summary>The zoom of the image, so frames keep their width on screen.</summary>
    public double Zoom { get; set; } = 1;

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (Fit(dirtyRect.Size) is not { } fit || Marks.Count == 0)
        {
            return;
        }

        var (scale, origin) = fit;

        foreach (var mark in Marks)
        {
            var bounds = new RectF(
                (float)(origin.X + (mark.Bounds.X * scale)),
                (float)(origin.Y + (mark.Bounds.Y * scale)),
                (float)(mark.Bounds.Width * scale),
                (float)(mark.Bounds.Height * scale));

            DrawMark(canvas, mark, bounds.Inflate(2, 2));
        }
    }

    /// <summary>
    /// How the image is scaled and where its top left corner lies in a view of <paramref name="viewSize"/>, or
    /// <see langword="null"/> while either size is unknown.
    /// </summary>
    public (double Scale, Point Origin)? Fit(Size viewSize)
    {
        if (ImagePixelSize.Width <= 0 || ImagePixelSize.Height <= 0 || viewSize.Width <= 0 || viewSize.Height <= 0)
        {
            return null;
        }

        var scale = Math.Min(viewSize.Width / ImagePixelSize.Width, viewSize.Height / ImagePixelSize.Height);
        var origin = new Point(
            (viewSize.Width - (ImagePixelSize.Width * scale)) / 2,
            (viewSize.Height - (ImagePixelSize.Height * scale)) / 2);

        return (scale, origin);
    }

    private void DrawMark(ICanvas canvas, ImageMark mark, RectF bounds)
    {
        var zoom = (float)Math.Max(Zoom, 1);

        if (mark.IsSelected)
        {
            canvas.FillColor = mark.Color.WithAlpha(SelectedFillAlpha);
            canvas.FillRoundedRectangle(bounds, 3 / zoom);
        }

        canvas.StrokeColor = mark.Color;
        canvas.StrokeSize = (mark.IsSelected ? SelectedStrokeWidth : StrokeWidth) / zoom;
        canvas.DrawRoundedRectangle(bounds, 3 / zoom);
    }
}
