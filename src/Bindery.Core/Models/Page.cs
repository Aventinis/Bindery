namespace Bindery.Core.Models;

/// <summary>
/// A logical book page cut from a capture. Its position in the book follows from the capture's
/// position and <see cref="Side"/>; it is not stored.
/// </summary>
/// <param name="Id">Unique identifier; also names the page image file.</param>
/// <param name="BookId">The book this page belongs to.</param>
/// <param name="CaptureId">The capture this page was cut from.</param>
/// <param name="Side">Which part of the capture this page is.</param>
/// <param name="ProcessingState">Progress of image processing and OCR for this page.</param>
/// <param name="ProcessingError">Error message of the last failed processing attempt.</param>
public sealed record Page(
    Guid Id,
    Guid BookId,
    Guid CaptureId,
    PageSide Side,
    PageProcessingState ProcessingState,
    string? ProcessingError);
