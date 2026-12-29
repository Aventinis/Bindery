namespace Bindery.Core.Models;

/// <summary>
/// A physical book being digitized.
/// </summary>
/// <param name="Id">Unique identifier.</param>
/// <param name="Title">Title shown in the library and written to the e-book.</param>
/// <param name="Author">Author, if known.</param>
/// <param name="Language">Language of the text as BCP 47 tag (e.g. <c>de</c>), if known.</param>
/// <param name="Status">Where the book is in the digitization workflow.</param>
/// <param name="CoverPageId">Page used as cover, if one was chosen.</param>
/// <param name="CreatedAt">When the book was created.</param>
/// <param name="UpdatedAt">When the book's metadata was last changed.</param>
public sealed record Book(
    Guid Id,
    string Title,
    string? Author,
    string? Language,
    BookStatus Status,
    Guid? CoverPageId,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
