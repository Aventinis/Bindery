namespace Bindery.Storage.Database.Migrations;

/// <summary>
/// Chapters get a level (#52): a part holds the chapters after it, so the table of contents has two levels. Existing
/// chapters are chapters. Changing the level of one of the user's chapters changes what the e-book holds, which the
/// triggers of migration 010 do not see.
/// </summary>
internal static class Migration012ChapterLevels
{
    public static Migration Instance { get; } = new(12, "Chapter levels", """
        ALTER TABLE chapters ADD COLUMN level INTEGER NOT NULL DEFAULT 0;

        CREATE TRIGGER content_chapters_level AFTER UPDATE OF level ON chapters
        WHEN (OLD.source = 1 OR NEW.source = 1) AND OLD.level IS NOT NEW.level
        BEGIN
            UPDATE books SET content_version = content_version + 1 WHERE id = NEW.book_id;
        END;
        """);
}
