namespace Bindery.Core.Export;

/// <summary>The picture of an illustration page, or a picture within a text page (#92), for the e-book.</summary>
/// <param name="PageId">The illustration page, or the text page that holds the picture.</param>
/// <param name="ImagePath">A JPEG file with the picture.</param>
/// <param name="PictureId">
/// The picture within a text page (<see cref="Text.TextParagraph.PictureId"/>); <see langword="null"/> for an
/// illustration page.
/// </param>
public sealed record EpubIllustration(Guid PageId, string ImagePath, Guid? PictureId = null)
{
    /// <summary>What the paragraphs that place it name: the picture, else the illustration page.</summary>
    public Guid Key => PictureId ?? PageId;
}
