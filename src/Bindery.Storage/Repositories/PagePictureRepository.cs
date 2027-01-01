using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Storage.Database;
using Microsoft.Data.Sqlite;

namespace Bindery.Storage.Repositories;

/// <inheritdoc cref="IPagePictureRepository"/>
internal sealed class PagePictureRepository(SqliteConnectionFactory connections) : IPagePictureRepository
{
    private const int Completed = (int)PageProcessingState.Completed;
    private const int Suggested = (int)PictureSource.Suggested;
    private const int TextRole = (int)PageRole.Text;
    private const int IllustrationRole = (int)PageRole.Illustration;

    public async Task<IReadOnlyList<PagePicture>> GetForBookAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection
            .CreateCommand(
                """
                SELECT pp.id, pp.page_id, pp.x, pp.y, pp.width, pp.height, pp.source, pp.dismissed
                FROM page_pictures pp
                JOIN pages p ON p.id = pp.page_id
                WHERE p.book_id = $book
                ORDER BY pp.page_id, pp.y, pp.x;
                """)
            .WithParameter("$book", SqliteValues.FromGuid(bookId));

        return await command.ReadAllAsync(Map, cancellationToken);
    }

    public async Task<IReadOnlyList<PagePicture>> GetForPageAsync(Guid pageId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection
            .CreateCommand(
                """
                SELECT id, page_id, x, y, width, height, source, dismissed
                FROM page_pictures
                WHERE page_id = $page
                ORDER BY y, x;
                """)
            .WithParameter("$page", SqliteValues.FromGuid(pageId));

        return await command.ReadAllAsync(Map, cancellationToken);
    }

    public async Task<IReadOnlyList<OutdatedPage>> GetOutdatedAsync(
        int version,
        int limit,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);

        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection
            .CreateCommand(
                $"""
                SELECT p.id, p.book_id
                FROM pages p
                JOIN page_layouts l ON l.page_id = p.id
                JOIN captures c ON c.id = p.capture_id
                JOIN books b ON b.id = p.book_id
                WHERE p.processing_state = {Completed}
                    AND p.role IN ({TextRole}, {IllustrationRole})
                    AND p.picture_version < $version
                ORDER BY b.created_at, b.id, c.position, p.side
                LIMIT $limit;
                """)
            .WithParameter("$version", version)
            .WithParameter("$limit", limit);

        return await command.ReadAllAsync(reader => new OutdatedPage(reader.GetGuidValue(0), reader.GetGuidValue(1)), cancellationToken);
    }

    public async Task<bool> ReplaceAsync(
        Guid pageId,
        IReadOnlyList<PictureRegion> regions,
        int version,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(regions);

        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        await using var guard = connection
            .CreateCommand(
                $"""
                UPDATE pages SET picture_version = $version
                WHERE id = $id AND processing_state = {Completed} AND picture_version < $version;
                """,
                transaction)
            .WithParameter("$id", SqliteValues.FromGuid(pageId))
            .WithParameter("$version", version);

        if (await guard.ExecuteNonQueryAsync(cancellationToken) == 0)
        {
            return false;
        }

        await SaveAsync(connection, transaction, pageId, regions, version, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return true;
    }

    public async Task MarkAsync(Guid pageId, int version, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection
            .CreateCommand("UPDATE pages SET picture_version = $version WHERE id = $id AND picture_version < $version;")
            .WithParameter("$id", SqliteValues.FromGuid(pageId))
            .WithParameter("$version", version);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>
    /// Replaces the page's suggested pictures with <paramref name="regions"/> and records <paramref name="version"/>
    /// within <paramref name="transaction"/>; pictures the user marked and dismissed ones stay. If the suggestions
    /// stay the same, their rows are left alone, so the e-book does not count as changed.
    /// </summary>
    internal static async Task SaveAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Guid pageId,
        IReadOnlyList<PictureRegion> regions,
        int version,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(regions);

        var page = SqliteValues.FromGuid(pageId);
        var stored = await StoredAsync(connection, transaction, page, cancellationToken);
        var kept = stored.Where(IsKept).Select(picture => picture.Region).ToList();
        var wanted = regions.Where(region => !kept.Any(other => Overlaps(region, other))).ToList();
        var suggested = stored.Where(picture => !IsKept(picture)).Select(picture => picture.Region).ToList();

        if (!SameRegions(suggested, wanted))
        {
            await using var delete = connection
                .CreateCommand($"DELETE FROM page_pictures WHERE page_id = $page AND source = {Suggested} AND dismissed = 0;", transaction)
                .WithParameter("$page", page);
            await delete.ExecuteNonQueryAsync(cancellationToken);

            foreach (var region in wanted)
            {
                await InsertAsync(connection, transaction, page, region, cancellationToken);
            }
        }

        await using var mark = connection
            .CreateCommand("UPDATE pages SET picture_version = $version WHERE id = $page;", transaction)
            .WithParameter("$page", page)
            .WithParameter("$version", version);
        await mark.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>The page's pictures as stored.</summary>
    private static async Task<IReadOnlyList<PagePicture>> StoredAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string page,
        CancellationToken cancellationToken)
    {
        await using var command = connection
            .CreateCommand(
                "SELECT id, page_id, x, y, width, height, source, dismissed FROM page_pictures WHERE page_id = $page;",
                transaction)
            .WithParameter("$page", page);

        return await command.ReadAllAsync(Map, cancellationToken);
    }

    /// <summary>Whether a picture stays whatever a search finds: marked by the user or dismissed.</summary>
    private static bool IsKept(PagePicture picture)
    {
        return picture.Source != PictureSource.Suggested || picture.IsDismissed;
    }

    /// <summary>Whether both hold the same regions, in any order.</summary>
    private static bool SameRegions(List<PictureRegion> first, List<PictureRegion> second)
    {
        return first.Count == second.Count && first.All(second.Contains) && second.All(first.Contains);
    }

    private static async Task InsertAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string page,
        PictureRegion region,
        CancellationToken cancellationToken)
    {
        await using var command = connection
            .CreateCommand(
                $"""
                INSERT INTO page_pictures (id, page_id, x, y, width, height, source)
                VALUES ($id, $page, $x, $y, $width, $height, {Suggested});
                """,
                transaction)
            .WithParameter("$id", SqliteValues.FromGuid(Guid.CreateVersion7()))
            .WithParameter("$page", page)
            .WithParameter("$x", region.Left)
            .WithParameter("$y", region.Top)
            .WithParameter("$width", region.Width)
            .WithParameter("$height", region.Height);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>Whether the centre of <paramref name="region"/> lies in <paramref name="other"/>: the same picture.</summary>
    private static bool Overlaps(PictureRegion region, PictureRegion other)
    {
        return other.Contains(region.Left + (region.Width / 2), region.Top + (region.Height / 2));
    }

    private static PagePicture Map(SqliteDataReader reader)
    {
        var region = new PictureRegion(reader.GetDouble(2), reader.GetDouble(3), reader.GetDouble(4), reader.GetDouble(5));

        return new PagePicture(
            reader.GetGuidValue(0),
            reader.GetGuidValue(1),
            region,
            (PictureSource)reader.GetInt32(6),
            reader.GetInt32(7) != 0);
    }
}
