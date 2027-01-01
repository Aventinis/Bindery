using Bindery.Core.Export;

namespace Bindery.Core.Reading;

/// <summary>
/// A book opened for reading: its e-book file, the file's structure and where to continue.
/// </summary>
/// <param name="BookId">The book.</param>
/// <param name="FilePath">The e-book file.</param>
/// <param name="Outline">Structure of the e-book file.</param>
/// <param name="Position">Where to continue; the start for a book read for the first time.</param>
/// <param name="Ebook">
/// Whether the e-book still matches the book and the app's rules; an outdated or improvable e-book is still shown, and
/// the reader offers to make it again.
/// </param>
public sealed record ReaderBook(
    Guid BookId,
    string FilePath,
    EpubOutline Outline,
    ReadingPosition Position,
    EbookState Ebook = EbookState.Current);
