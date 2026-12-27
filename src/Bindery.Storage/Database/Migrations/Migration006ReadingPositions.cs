namespace Bindery.Storage.Database.Migrations;

/// <summary>
/// The reader's position per book: a paragraph of the whole e-book text, the characters of it on earlier pages and
/// how far through the book that is.
/// </summary>
internal static class Migration006ReadingPositions
{
    public static Migration Instance { get; } = new(6, "Reading positions", """
        CREATE TABLE reading_positions (
            book_id     TEXT    NOT NULL PRIMARY KEY REFERENCES books (id) ON DELETE CASCADE,
            paragraph   INTEGER NOT NULL,
            char_offset INTEGER NOT NULL,
            progress    REAL    NOT NULL,
            updated_at  INTEGER NOT NULL
        );
        """);
}
