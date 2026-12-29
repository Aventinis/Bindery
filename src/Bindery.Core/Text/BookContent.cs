using Bindery.Core.Models;

namespace Bindery.Core.Text;

/// <summary>
/// Everything an export needs of a book: its metadata, its cover page and its text divided into chapters.
/// </summary>
/// <param name="Book">The book with title, author and language.</param>
/// <param name="CoverPageId">
/// The page chosen as cover, else the first page of the book; <see langword="null"/> if the book has no pages.
/// </param>
/// <param name="Sections">The text before the first chapter (if any) and the chapters, in reading order.</param>
public sealed record BookContent(Book Book, Guid? CoverPageId, IReadOnlyList<ChapterText> Sections);
