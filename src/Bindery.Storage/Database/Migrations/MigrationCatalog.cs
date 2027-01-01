namespace Bindery.Storage.Database.Migrations;

/// <summary>
/// All schema migrations in order. Append new migrations; never edit or remove existing ones.
/// </summary>
internal static class MigrationCatalog
{
    public static IReadOnlyList<Migration> All { get; } =
    [
        Migration001InitialSchema.Instance,
        Migration002CaptureSplits.Instance,
        Migration003PageLayouts.Instance,
        Migration004PageRoles.Instance,
        Migration005ChapterStarts.Instance,
        Migration006ReadingPositions.Instance,
        Migration007ReaderSettings.Instance,
        Migration008PageDerivation.Instance,
        Migration009WordDismissals.Instance,
        Migration010ContentVersion.Instance,
        Migration011EbookRules.Instance,
        Migration012ChapterLevels.Instance,
        Migration013PagePictures.Instance,
    ];
}
