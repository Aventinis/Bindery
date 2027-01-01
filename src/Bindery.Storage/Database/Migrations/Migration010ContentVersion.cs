namespace Bindery.Storage.Database.Migrations;

/// <summary>
/// A counter per book that rises whenever something the e-book is made of changes, and the counter the last export
/// was made at (#61). Triggers raise the counter, so no code path that writes these rows can forget it.
/// </summary>
/// <remarks>
/// Counted: title, author, language and cover; captures added, deleted, moved or switched between single and double
/// page; split lines; pages added or deleted and their roles; page texts and their source (not their confidence);
/// layouts; the user's chapters and the chapter starts the user dismissed. Not counted: suggested chapters, which are
/// replaced on every export and derive from what is counted, and the processing state. Existing e-books have no
/// export counter yet, so they count as outdated until they are made again.
/// </remarks>
internal static class Migration010ContentVersion
{
    public static Migration Instance { get; } = new(10, "Content version", """
        ALTER TABLE books ADD COLUMN content_version INTEGER NOT NULL DEFAULT 0;
        ALTER TABLE books ADD COLUMN exported_version INTEGER NULL;

        CREATE TRIGGER content_books_update AFTER UPDATE OF title, author, language, cover_page_id ON books
        WHEN OLD.title IS NOT NEW.title
            OR OLD.author IS NOT NEW.author
            OR OLD.language IS NOT NEW.language
            OR OLD.cover_page_id IS NOT NEW.cover_page_id
        BEGIN
            UPDATE books SET content_version = content_version + 1 WHERE id = NEW.id;
        END;

        CREATE TRIGGER content_captures_insert AFTER INSERT ON captures
        BEGIN
            UPDATE books SET content_version = content_version + 1 WHERE id = NEW.book_id;
        END;

        CREATE TRIGGER content_captures_delete AFTER DELETE ON captures
        BEGIN
            UPDATE books SET content_version = content_version + 1 WHERE id = OLD.book_id;
        END;

        CREATE TRIGGER content_captures_update AFTER UPDATE OF position, mode ON captures
        WHEN OLD.position IS NOT NEW.position OR OLD.mode IS NOT NEW.mode
        BEGIN
            UPDATE books SET content_version = content_version + 1 WHERE id = NEW.book_id;
        END;

        CREATE TRIGGER content_capture_splits_insert AFTER INSERT ON capture_splits
        BEGIN
            UPDATE books SET content_version = content_version + 1
            WHERE id = (SELECT book_id FROM captures WHERE id = NEW.capture_id);
        END;

        CREATE TRIGGER content_capture_splits_update AFTER UPDATE OF split_x ON capture_splits
        WHEN OLD.split_x IS NOT NEW.split_x
        BEGIN
            UPDATE books SET content_version = content_version + 1
            WHERE id = (SELECT book_id FROM captures WHERE id = NEW.capture_id);
        END;

        CREATE TRIGGER content_capture_splits_delete AFTER DELETE ON capture_splits
        BEGIN
            UPDATE books SET content_version = content_version + 1
            WHERE id = (SELECT book_id FROM captures WHERE id = OLD.capture_id);
        END;

        CREATE TRIGGER content_pages_insert AFTER INSERT ON pages
        BEGIN
            UPDATE books SET content_version = content_version + 1 WHERE id = NEW.book_id;
        END;

        CREATE TRIGGER content_pages_delete AFTER DELETE ON pages
        BEGIN
            UPDATE books SET content_version = content_version + 1 WHERE id = OLD.book_id;
        END;

        CREATE TRIGGER content_pages_role AFTER UPDATE OF role ON pages
        WHEN OLD.role IS NOT NEW.role
        BEGIN
            UPDATE books SET content_version = content_version + 1 WHERE id = NEW.book_id;
        END;

        CREATE TRIGGER content_page_texts_insert AFTER INSERT ON page_texts
        BEGIN
            UPDATE books SET content_version = content_version + 1
            WHERE id = (SELECT book_id FROM pages WHERE id = NEW.page_id);
        END;

        CREATE TRIGGER content_page_texts_update AFTER UPDATE OF text, source ON page_texts
        WHEN OLD.text IS NOT NEW.text OR OLD.source IS NOT NEW.source
        BEGIN
            UPDATE books SET content_version = content_version + 1
            WHERE id = (SELECT book_id FROM pages WHERE id = NEW.page_id);
        END;

        CREATE TRIGGER content_page_texts_delete AFTER DELETE ON page_texts
        BEGIN
            UPDATE books SET content_version = content_version + 1
            WHERE id = (SELECT book_id FROM pages WHERE id = OLD.page_id);
        END;

        CREATE TRIGGER content_page_layouts_insert AFTER INSERT ON page_layouts
        BEGIN
            UPDATE books SET content_version = content_version + 1
            WHERE id = (SELECT book_id FROM pages WHERE id = NEW.page_id);
        END;

        CREATE TRIGGER content_page_layouts_update AFTER UPDATE OF layout ON page_layouts
        WHEN OLD.layout IS NOT NEW.layout
        BEGIN
            UPDATE books SET content_version = content_version + 1
            WHERE id = (SELECT book_id FROM pages WHERE id = NEW.page_id);
        END;

        CREATE TRIGGER content_page_layouts_delete AFTER DELETE ON page_layouts
        BEGIN
            UPDATE books SET content_version = content_version + 1
            WHERE id = (SELECT book_id FROM pages WHERE id = OLD.page_id);
        END;

        CREATE TRIGGER content_chapters_insert AFTER INSERT ON chapters
        WHEN NEW.source = 1
        BEGIN
            UPDATE books SET content_version = content_version + 1 WHERE id = NEW.book_id;
        END;

        CREATE TRIGGER content_chapters_delete AFTER DELETE ON chapters
        WHEN OLD.source = 1
        BEGIN
            UPDATE books SET content_version = content_version + 1 WHERE id = OLD.book_id;
        END;

        CREATE TRIGGER content_chapters_update AFTER UPDATE ON chapters
        WHEN (OLD.source = 1 OR NEW.source = 1)
            AND (OLD.title IS NOT NEW.title
                OR OLD.source IS NOT NEW.source
                OR OLD.start_page_id IS NOT NEW.start_page_id
                OR OLD.start_paragraph IS NOT NEW.start_paragraph)
        BEGIN
            UPDATE books SET content_version = content_version + 1 WHERE id = NEW.book_id;
        END;

        CREATE TRIGGER content_chapter_dismissals_insert AFTER INSERT ON chapter_dismissals
        BEGIN
            UPDATE books SET content_version = content_version + 1
            WHERE id = (SELECT book_id FROM pages WHERE id = NEW.page_id);
        END;

        CREATE TRIGGER content_chapter_dismissals_delete AFTER DELETE ON chapter_dismissals
        BEGIN
            UPDATE books SET content_version = content_version + 1
            WHERE id = (SELECT book_id FROM pages WHERE id = OLD.page_id);
        END;
        """);
}
