namespace Bindery.Core.Imaging;

/// <summary>
/// Width and height of an image in pixels.
/// </summary>
/// <param name="Width">Width in pixels.</param>
/// <param name="Height">Height in pixels.</param>
public readonly record struct PixelSize(int Width, int Height);
