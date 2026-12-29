namespace Bindery.Storage.Database.Migrations;

/// <summary>
/// The role of a page (text, illustration, contents, skip) and whether the user chose it. Existing pages
/// become text with a suggested role; the next recognition may suggest another one.
/// </summary>
internal static class Migration004PageRoles
{
    public static Migration Instance { get; } = new(4, "Page roles", """
        ALTER TABLE pages ADD COLUMN role INTEGER NOT NULL DEFAULT 0;
        ALTER TABLE pages ADD COLUMN role_source INTEGER NOT NULL DEFAULT 0;
        """);
}
