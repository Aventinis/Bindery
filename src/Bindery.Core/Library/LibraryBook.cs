using Bindery.Core.Models;
using Bindery.Core.Processing;

namespace Bindery.Core.Library;

/// <summary>
/// A book as the library lists it: the book with how far it is.
/// </summary>
/// <param name="Book">The stored book.</param>
/// <param name="CaptureCount">Number of photos taken.</param>
/// <param name="Progress">Processing state of its pages.</param>
/// <param name="HasExport">Whether an e-book was exported from it.</param>
/// <param name="ReadingProgress">How far it was read (0–1), or <see langword="null"/> if it was never opened in the reader.</param>
/// <param name="IsExportOutdated">Whether the book changed since its e-book was made (see <see cref="Export.EbookState"/>).</param>
public sealed record LibraryBook(
    Book Book,
    int CaptureCount,
    BookProcessingProgress Progress,
    bool HasExport,
    double? ReadingProgress = null,
    bool IsExportOutdated = false);
