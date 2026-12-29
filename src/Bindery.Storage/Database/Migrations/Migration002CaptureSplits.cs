namespace Bindery.Storage.Database.Migrations;

/// <summary>
/// Split lines of double-page captures: the position as a fraction of the upright image's width, whether
/// it was detected or set by the user, and the detection's confidence.
/// </summary>
internal static class Migration002CaptureSplits
{
    public static Migration Instance { get; } = new(2, "Capture split lines", """
        CREATE TABLE capture_splits (
            capture_id TEXT    NOT NULL PRIMARY KEY REFERENCES captures (id) ON DELETE CASCADE,
            split_x    REAL    NOT NULL,
            source     INTEGER NOT NULL,
            confidence REAL    NULL,
            updated_at INTEGER NOT NULL
        );
        """);
}
