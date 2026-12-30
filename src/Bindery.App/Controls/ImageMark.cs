namespace Bindery.App.Controls;

/// <summary>
/// A frame drawn over an image of <see cref="ZoomImage"/>, e.g. around a word worth checking.
/// </summary>
/// <param name="Bounds">Where the frame is, in pixels of the image (<see cref="ZoomImage.ImagePixelSize"/>).</param>
/// <param name="Color">The colour of the frame.</param>
/// <param name="IsSelected">Whether the frame is the one the user chose; it is drawn bolder and filled.</param>
public sealed record ImageMark(Rect Bounds, Color Color, bool IsSelected);
