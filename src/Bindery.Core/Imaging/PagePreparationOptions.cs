namespace Bindery.Core.Imaging;

/// <summary>
/// Which steps prepare a page image for text recognition. Every step can be switched off, e.g. to measure
/// its effect.
/// </summary>
public sealed record PagePreparationOptions
{
    /// <summary>Settings for text recognition: at most 2048 px, all steps on.</summary>
    public static PagePreparationOptions ForRecognition { get; } = new();

    /// <summary>Longer edge of the prepared page in pixels; smaller pages are never enlarged.</summary>
    public int MaxLongEdge { get; init; } = 2048;

    /// <summary>Straightens text lines that run at a slant.</summary>
    public bool Deskew { get; init; } = true;

    /// <summary>Cuts away the background around the paper (table, fingers, the edge of the book).</summary>
    public bool CropToPage { get; init; } = true;

    /// <summary>Writes the page in shades of grey.</summary>
    public bool Grayscale { get; init; } = true;

    /// <summary>
    /// Writes only this part of the prepared page, in fractions of it – a picture within a text page (#92) –, or the
    /// whole page if <see langword="null"/>. <see cref="MaxLongEdge"/> then applies to the part.
    /// </summary>
    public PictureRegion? Region { get; init; }
}
