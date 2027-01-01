using Bindery.Core.Text;

namespace Bindery.Core.Export;

/// <summary>
/// What goes into an e-book: its metadata, an optional cover image and the text in sections.
/// </summary>
/// <param name="Id">The book's id; the e-book's identifier stays the same when the book is exported again.</param>
/// <param name="Title">The book's title.</param>
/// <param name="Author">The author, if known.</param>
/// <param name="Language">The language of the text as BCP 47 tag, if known.</param>
/// <param name="Modified">When the e-book was made.</param>
/// <param name="CoverImagePath">A JPEG file with the cover, or <see langword="null"/> for an e-book without cover.</param>
/// <param name="Sections">The text before the first chapter (if any) and the chapters, in reading order.</param>
/// <param name="Illustrations">
/// The pictures of the illustration pages in <paramref name="Sections"/>; an illustration without a picture here is
/// left out.
/// </param>
public sealed record EpubDocument(
    Guid Id,
    string Title,
    string? Author,
    string? Language,
    DateTimeOffset Modified,
    string? CoverImagePath,
    IReadOnlyList<ChapterText> Sections,
    IReadOnlyList<EpubIllustration> Illustrations);
