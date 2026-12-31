using Bindery.Core.Models;

namespace Bindery.Core.Text;

/// <summary>
/// A page as the user checks it against its photo.
/// </summary>
/// <param name="Page">The page.</param>
/// <param name="Text">
/// The text to edit (<see cref="IEditableTextFormatter"/>): what the user saved, else the recognized text with its
/// paragraphs and headings; empty if the page has no text yet.
/// </param>
/// <param name="Source">Where the text comes from, or <see langword="null"/> if the page has none yet.</param>
/// <param name="Confidence">OCR confidence between 0 and 1, if known.</param>
/// <param name="CanRevert">Whether the recognized text can be restored (the page's layout is stored).</param>
/// <param name="Words">
/// The recognized words with their place in the prepared image, to mark them (<see cref="WordMarks"/>);
/// <see langword="null"/> if the page has no stored layout or the user edited its text.
/// </param>
public sealed record PageReview(
    Page Page,
    string Text,
    PageTextSource? Source,
    double? Confidence,
    bool CanRevert,
    ReviewWords? Words = null)
{
    /// <summary>Whether the user edited the text.</summary>
    public bool IsEdited => Source == PageTextSource.UserEdited;

    /// <summary>Whether the recognized text is uncertain and worth checking (<see cref="TextConfidence"/>).</summary>
    public bool IsUncertain => Source is { } source && TextConfidence.IsUncertain(source, Confidence);
}
