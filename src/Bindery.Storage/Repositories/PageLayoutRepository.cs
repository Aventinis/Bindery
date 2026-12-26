using Bindery.Core.Ocr;
using Bindery.Core.Storage;
using Bindery.Storage.Database;
using Bindery.Storage.Layouts;
using Microsoft.Data.Sqlite;

namespace Bindery.Storage.Repositories;

/// <inheritdoc cref="IPageLayoutRepository"/>
internal sealed class PageLayoutRepository(SqliteConnectionFactory connections) : IPageLayoutRepository
{
    public async Task<OcrResult?> GetAsync(Guid pageId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection
            .CreateCommand("SELECT image_width, image_height, layout FROM page_layouts WHERE page_id = $page;")
            .WithParameter("$page", SqliteValues.FromGuid(pageId));

        return await command.ReadSingleOrDefaultAsync(Map, cancellationToken);
    }

    /// <summary>Creates or replaces the layout of a page within <paramref name="transaction"/>.</summary>
    internal static async Task SaveAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Guid pageId,
        OcrResult layout,
        long updatedAt,
        CancellationToken cancellationToken)
    {
        await using var command = connection
            .CreateCommand(
                """
                INSERT INTO page_layouts (page_id, image_width, image_height, layout, updated_at)
                VALUES ($page, $width, $height, $layout, $updated)
                ON CONFLICT (page_id) DO UPDATE SET
                    image_width = excluded.image_width,
                    image_height = excluded.image_height,
                    layout = excluded.layout,
                    updated_at = excluded.updated_at;
                """,
                transaction)
            .WithParameter("$page", SqliteValues.FromGuid(pageId))
            .WithParameter("$width", layout.ImageWidth)
            .WithParameter("$height", layout.ImageHeight)
            .WithParameter("$layout", LayoutSerializer.Serialize(layout))
            .WithParameter("$updated", updatedAt);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static OcrResult Map(SqliteDataReader reader)
    {
        return LayoutSerializer.Deserialize(reader.GetString(2), reader.GetInt32(0), reader.GetInt32(1));
    }
}
