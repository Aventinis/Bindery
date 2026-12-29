namespace Bindery.Storage.Database.Migrations;

/// <summary>
/// Chapters start at a paragraph of a page (several chapters may start on one page) and are either suggested or
/// chosen by the user; deleted chapter starts are remembered so they are not suggested again. SQLite cannot drop
/// the old unique constraint on the start page, so the table is rebuilt; existing chapters start at the page's
/// first paragraph and count as the user's.
/// </summary>
internal static class Migration005ChapterStarts
{
    public static Migration Instance { get; } = new(5, "Chapter starts", """
        CREATE TABLE chapters_new (
            id              TEXT    NOT NULL PRIMARY KEY,
            book_id         TEXT    NOT NULL REFERENCES books (id) ON DELETE CASCADE,
            start_page_id   TEXT    NOT NULL REFERENCES pages (id) ON DELETE CASCADE,
            start_paragraph INTEGER NOT NULL,
            title           TEXT    NOT NULL,
            source          INTEGER NOT NULL,
            UNIQUE (start_page_id, start_paragraph)
        );

        INSERT INTO chapters_new (id, book_id, start_page_id, start_paragraph, title, source)
        SELECT id, book_id, start_page_id, 0, title, 1 FROM chapters;

        DROP TABLE chapters;
        ALTER TABLE chapters_new RENAME TO chapters;
        CREATE INDEX ix_chapters_book ON chapters (book_id);

        CREATE TABLE chapter_dismissals (
            page_id   TEXT    NOT NULL REFERENCES pages (id) ON DELETE CASCADE,
            paragraph INTEGER NOT NULL,
            PRIMARY KEY (page_id, paragraph)
        );
        """);
}
