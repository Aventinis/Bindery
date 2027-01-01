namespace Bindery.Storage.Database.Migrations;

/// <summary>
/// The versions of the rules a book's e-book was made with (#83), so an app update with better rules can offer to make
/// it again. E-books exported since migration 010 were made with the first version of every rule set; they get that
/// value, so they do not count as improvable. E-books without a recorded export already count as outdated.
/// </summary>
internal static class Migration011EbookRules
{
    public static Migration Instance { get; } = new(11, "E-book rules", """
        ALTER TABLE books ADD COLUMN exported_rules TEXT NULL;

        UPDATE books SET exported_rules = 'content:1;epub:1;text:1' WHERE exported_version IS NOT NULL;
        """);
}
