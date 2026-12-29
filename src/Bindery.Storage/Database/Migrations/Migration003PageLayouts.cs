namespace Bindery.Storage.Database.Migrations;

/// <summary>
/// The recognized layout of pages (blocks, lines and words with positions, as JSON). Pages recognized before
/// have no layout, so completed pages go back to pending and are recognized again; text the user edited is
/// kept by the queue.
/// </summary>
internal static class Migration003PageLayouts
{
    public static Migration Instance { get; } = new(3, "Page layouts", """
        CREATE TABLE page_layouts (
            page_id      TEXT    NOT NULL PRIMARY KEY REFERENCES pages (id) ON DELETE CASCADE,
            image_width  INTEGER NOT NULL,
            image_height INTEGER NOT NULL,
            layout       TEXT    NOT NULL,
            updated_at   INTEGER NOT NULL
        );

        UPDATE pages SET processing_state = 0, processing_error = NULL WHERE processing_state = 2;
        """);
}
