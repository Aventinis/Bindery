using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Storage.Database;
using Microsoft.Data.Sqlite;

namespace Bindery.Storage.Repositories;

/// <inheritdoc cref="IPageTextRepository"/>
internal sealed class PageTextRepository(
    SqliteConnectionFactory connections,
    TimeProvider timeProvider) : IPageTextRepository
{
    public async Task<PageText> SaveAsync(
        Guid pageId,
        string text,
        PageTextSource source,
        double? confidence,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (confidence is < 0 or > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(confidence), confidence, "Confidence must be between 0 and 1.");
        }

        var pageText = new PageText(pageId, text, source, confidence, timeProvider.GetUtcNow());

        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        await EnsurePageExistsAsync(connection, transaction, pageId, cancellationToken);

        await using var command = connection
            .CreateCommand(
                """
                INSERT INTO page_texts (page_id, text, source, confidence, updated_at)
                VALUES ($page, $text, $source, $confidence, $updated)
                ON CONFLICT (page_id) DO UPDATE SET
                    text = excluded.text,
                    source = excluded.source,
                    confidence = excluded.confidence,
                    updated_at = excluded.updated_at;
                """,
                transaction)
            .WithParameter("$page", SqliteValues.FromGuid(pageId))
            .WithParameter("$text", pageText.Text)
            .WithParameter("$source", SqliteValues.FromEnum(pageText.Source))
            .WithParameter("$confidence", pageText.Confidence)
            .WithParameter("$updated", SqliteValues.FromTimestamp(pageText.UpdatedAt));

        await command.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return pageText;
    }

    public async Task<PageText?> GetAsync(Guid pageId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection
            .CreateCommand("SELECT page_id, text, source, confidence, updated_at FROM page_texts WHERE page_id = $page;")
            .WithParameter("$page", SqliteValues.FromGuid(pageId));

        return await command.ReadSingleOrDefaultAsync(Map, cancellationToken);
    }

    private static async Task EnsurePageExistsAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Guid pageId,
        CancellationToken cancellationToken)
    {
        await using var command = connection
            .CreateCommand("SELECT COUNT(*) FROM pages WHERE id = $page;", transaction)
            .WithParameter("$page", SqliteValues.FromGuid(pageId));

        if (await command.ExecuteInt64Async(cancellationToken) == 0)
        {
            throw new EntityNotFoundException(nameof(Page), pageId);
        }
    }

    private static PageText Map(SqliteDataReader reader)
    {
        return new PageText(
            reader.GetGuidValue(0),
            reader.GetString(1),
            (PageTextSource)reader.GetInt32(2),
            reader.GetNullableDouble(3),
            reader.GetTimestamp(4));
    }
}
