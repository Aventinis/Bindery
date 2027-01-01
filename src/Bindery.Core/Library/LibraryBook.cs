using Bindery.Core.Export;
using Bindery.Core.Models;
using Bindery.Core.Processing;

namespace Bindery.Core.Library;

/// <summary>
/// A book as the library lists it: the book with how far it is.
/// </summary>
/// <param name="Book">The stored book.</param>
/// <param name="CaptureCount">Number of photos taken.</param>
/// <param name="Progress">Processing state of its pages.</param>
/// <param name="Ebook">Whether an e-book was exported from it and whether it still matches the book and the app's rules.</param>
/// <param name="ReadingProgress">How far it was read (0–1), or <see langword="null"/> if it was never opened in the reader.</param>
public sealed record LibraryBook(
    Book Book,
    int CaptureCount,
    BookProcessingProgress Progress,
    EbookState Ebook,
    double? ReadingProgress = null)
{
    /// <summary>Whether an e-book was exported from the book.</summary>
    public bool HasExport => Ebook != EbookState.None;
}
