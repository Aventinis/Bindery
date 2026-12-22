namespace Bindery.Storage.Database.Migrations;

/// <summary>
/// Books, captures, pages, page texts and chapters. Ids are stored as text (<c>Guid</c> "D" format),
/// timestamps as Unix milliseconds, enums as their integer values.
/// </summary>
internal static class Migration001InitialSchema
{
    public static Migration Instance { get; } = new(1, "Initial schema", """
        CREATE TABLE books (
            id            TEXT    NOT NULL PRIMARY KEY,
            title         TEXT    NOT NULL,
            author        TEXT    NULL,
            language      TEXT    NULL,
            status        INTEGER NOT NULL,
            cover_page_id TEXT    NULL REFERENCES pages (id) ON DELETE SET NULL,
            created_at    INTEGER NOT NULL,
            updated_at    INTEGER NOT NULL
        );

        CREATE TABLE captures (
            id          TEXT    NOT NULL PRIMARY KEY,
            book_id     TEXT    NOT NULL REFERENCES books (id) ON DELETE CASCADE,
            position    INTEGER NOT NULL,
            mode        INTEGER NOT NULL,
            captured_at INTEGER NOT NULL
        );

        CREATE INDEX ix_captures_book_position ON captures (book_id, position);

        CREATE TABLE pages (
            id               TEXT    NOT NULL PRIMARY KEY,
            book_id          TEXT    NOT NULL REFERENCES books (id) ON DELETE CASCADE,
            capture_id       TEXT    NOT NULL REFERENCES captures (id) ON DELETE CASCADE,
            side             INTEGER NOT NULL,
            processing_state INTEGER NOT NULL,
            processing_error TEXT    NULL,
            UNIQUE (capture_id, side)
        );

        CREATE INDEX ix_pages_book ON pages (book_id);

        CREATE TABLE page_texts (
            page_id    TEXT    NOT NULL PRIMARY KEY REFERENCES pages (id) ON DELETE CASCADE,
            text       TEXT    NOT NULL,
            source     INTEGER NOT NULL,
            confidence REAL    NULL,
            updated_at INTEGER NOT NULL
        );

        CREATE TABLE chapters (
            id            TEXT NOT NULL PRIMARY KEY,
            book_id       TEXT NOT NULL REFERENCES books (id) ON DELETE CASCADE,
            start_page_id TEXT NOT NULL UNIQUE REFERENCES pages (id) ON DELETE CASCADE,
            title         TEXT NOT NULL
        );

        CREATE INDEX ix_chapters_book ON chapters (book_id);
        """);
}
