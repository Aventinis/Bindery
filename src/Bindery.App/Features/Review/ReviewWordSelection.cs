namespace Bindery.App.Features.Review;

/// <summary>A marked word the user chose: where it stands in the text and where it is in the image.</summary>
/// <param name="Position">Where the word starts in the editor text.</param>
/// <param name="Length">The length of the word.</param>
/// <param name="Bounds">Where the word is in the image (pixels), or <see langword="null"/> if unknown.</param>
public sealed record ReviewWordSelection(int Position, int Length, Rect? Bounds);
