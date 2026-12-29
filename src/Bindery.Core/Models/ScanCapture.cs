namespace Bindery.Core.Models;

/// <summary>
/// One photo taken while scanning a book. Its image file is stored by <c>IBookFileStore</c>.
/// </summary>
/// <param name="Id">Unique identifier; also names the image file.</param>
/// <param name="BookId">The book this capture belongs to.</param>
/// <param name="Position">Zero-based position within the book; positions are contiguous.</param>
/// <param name="Mode">Whether the photo shows a double page or a single page.</param>
/// <param name="CapturedAt">When the photo was taken.</param>
public sealed record ScanCapture(
    Guid Id,
    Guid BookId,
    int Position,
    CaptureMode Mode,
    DateTimeOffset CapturedAt);
