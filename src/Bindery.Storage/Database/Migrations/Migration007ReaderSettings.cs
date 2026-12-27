namespace Bindery.Storage.Database.Migrations;

/// <summary>
/// The reader settings: one row for all books (font size, typeface, line spacing, margins, colours).
/// </summary>
internal static class Migration007ReaderSettings
{
    public static Migration Instance { get; } = new(7, "Reader settings", """
        CREATE TABLE reader_settings (
            id           INTEGER NOT NULL PRIMARY KEY CHECK (id = 1),
            font_size    INTEGER NOT NULL,
            font         INTEGER NOT NULL,
            line_spacing INTEGER NOT NULL,
            margins      INTEGER NOT NULL,
            theme        INTEGER NOT NULL,
            updated_at   INTEGER NOT NULL
        );
        """);
}
