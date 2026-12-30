namespace Bindery.Storage.Database.Migrations;

/// <summary>
/// The version of the rules that derived a page's text and suggested role from its layout (#46). Existing pages
/// start at 0, so they are derived once more from their stored layouts, without OCR.
/// </summary>
internal static class Migration008PageDerivation
{
    public static Migration Instance { get; } = new(8, "Page derivation version", """
        ALTER TABLE pages ADD COLUMN derivation_version INTEGER NOT NULL DEFAULT 0;
        """);
}
