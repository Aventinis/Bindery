namespace Bindery.Core.Reading;

/// <summary>
/// A book opened for reading: its e-book file, the file's structure and where to continue.
/// </summary>
/// <param name="BookId">The book.</param>
/// <param name="FilePath">The e-book file.</param>
/// <param name="Outline">Structure of the e-book file.</param>
/// <param name="Position">Where to continue; the start for a book read for the first time.</param>
/// <param name="IsOutdated">
/// Whether the book changed since the e-book was made; the reader still shows it and offers to make it again.
/// </param>
public sealed record ReaderBook(Guid BookId, string FilePath, EpubOutline Outline, ReadingPosition Position, bool IsOutdated = false);
