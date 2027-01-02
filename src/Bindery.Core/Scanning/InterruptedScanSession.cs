namespace Bindery.Core.Scanning;

/// <summary>
/// A scan session that was still open when the app was ended, ready to be offered to the user again.
/// </summary>
/// <param name="BookId">The book that was being photographed.</param>
/// <param name="Title">The book's title, for the question.</param>
/// <param name="InsertPosition">Where the next photo goes, within the book's captures; <see langword="null"/> when photos are appended.</param>
public sealed record InterruptedScanSession(Guid BookId, string Title, int? InsertPosition);
