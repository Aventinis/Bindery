namespace Bindery.Storage.Database.Migrations;

/// <summary>
/// The words the user kept as they are in a book, so no correction is suggested for them again (#67).
/// </summary>
internal static class Migration009WordDismissals
{
    public static Migration Instance { get; } = new(9, "Word dismissals", """
        CREATE TABLE word_dismissals (
            book_id TEXT NOT NULL REFERENCES books (id) ON DELETE CASCADE,
            word    TEXT NOT NULL COLLATE NOCASE,
            PRIMARY KEY (book_id, word)
        );
        """);
}
