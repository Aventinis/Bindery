namespace Bindery.Storage.Database.Migrations;

/// <summary>
/// Pictures on text pages (#92): each as a rectangle in fractions of the prepared page (<c>x</c>, <c>y</c>,
/// <c>width</c>, <c>height</c>), found by processing or marked by the user, possibly dismissed. Pages remember the
/// version of the rules they were searched with, so pages recognized before are searched again. A change to a
/// page's pictures changes what the e-book holds.
/// </summary>
internal static class Migration013PagePictures
{
    public static Migration Instance { get; } = new(13, "Page pictures", """
        CREATE TABLE page_pictures (
            id        TEXT    NOT NULL PRIMARY KEY,
            page_id   TEXT    NOT NULL REFERENCES pages (id) ON DELETE CASCADE,
            x         REAL    NOT NULL,
            y         REAL    NOT NULL,
            width     REAL    NOT NULL,
            height    REAL    NOT NULL,
            source    INTEGER NOT NULL,
            dismissed INTEGER NOT NULL DEFAULT 0
        );

        CREATE INDEX page_pictures_page ON page_pictures (page_id);

        ALTER TABLE pages ADD COLUMN picture_version INTEGER NOT NULL DEFAULT 0;

        CREATE TRIGGER content_page_pictures_insert AFTER INSERT ON page_pictures
        BEGIN
            UPDATE books SET content_version = content_version + 1
            WHERE id = (SELECT book_id FROM pages WHERE id = NEW.page_id);
        END;

        CREATE TRIGGER content_page_pictures_update AFTER UPDATE OF x, y, width, height, dismissed ON page_pictures
        WHEN OLD.x IS NOT NEW.x OR OLD.y IS NOT NEW.y OR OLD.width IS NOT NEW.width OR OLD.height IS NOT NEW.height
            OR OLD.dismissed IS NOT NEW.dismissed
        BEGIN
            UPDATE books SET content_version = content_version + 1
            WHERE id = (SELECT book_id FROM pages WHERE id = NEW.page_id);
        END;

        CREATE TRIGGER content_page_pictures_delete AFTER DELETE ON page_pictures
        BEGIN
            UPDATE books SET content_version = content_version + 1
            WHERE id = (SELECT book_id FROM pages WHERE id = OLD.page_id);
        END;
        """);
}
