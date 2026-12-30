using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Core.Text;
using Bindery.Storage.Database;
using Microsoft.Data.Sqlite;

namespace Bindery.Storage.Repositories;

/// <inheritdoc cref="IPageDerivationRepository"/>
internal sealed class PageDerivationRepository(
    SqliteConnectionFactory connections,
    TimeProvider timeProvider) : IPageDerivationRepository
{
    private const int Completed = (int)PageProcessingState.Completed;
    private const int UserEdited = (int)PageTextSource.UserEdited;
    private const int SuggestedRole = (int)PageRoleSource.Suggested;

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
                WHERE p.processing_state = {Completed} AND p.derivation_version < $version
                ORDER BY b.created_at, b.id, c.position, p.side
                LIMIT $limit;
                """)
            .WithParameter("$version", version)
            .WithParameter("$limit", limit);

        return await command.ReadAllAsync(Map, cancellationToken);
    }

    public async Task<bool> UpdateAsync(
        Guid pageId,
        DerivedPage derived,
        int version,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(derived);
        ArgumentNullException.ThrowIfNull(derived.Text, nameof(derived));

        if (derived.Confidence is < 0 or > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(derived), derived.Confidence, "Confidence must be between 0 and 1.");
        }

        if (!Enum.IsDefined(derived.SuggestedRole))
        {
            throw new ArgumentOutOfRangeException(nameof(derived), derived.SuggestedRole, "Unknown page role.");
        }

        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        if (!await StoreVersionAsync(connection, transaction, pageId, version, derived.SuggestedRole, cancellationToken))
        {
            return false;
        }

        await ReplaceTextAsync(connection, transaction, pageId, derived, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return true;
    }

    public async Task MarkAsync(Guid pageId, int version, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection
            .CreateCommand("UPDATE pages SET derivation_version = $version WHERE id = $id AND derivation_version < $version;")
            .WithParameter("$id", SqliteValues.FromGuid(pageId))
            .WithParameter("$version", version);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>
    /// Records the version and replaces a suggested role, if the page is still completed and older; the guard for
    /// the whole update.
    /// </summary>
    private static async Task<bool> StoreVersionAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Guid pageId,
        int version,
        PageRole role,
        CancellationToken cancellationToken)
    {
        await using var command = connection
            .CreateCommand(
                $"""
                UPDATE pages
                SET role = CASE WHEN role_source = {SuggestedRole} THEN $role ELSE role END,
                    derivation_version = $version
                WHERE id = $id AND processing_state = {Completed} AND derivation_version < $version;
                """,
                transaction)
            .WithParameter("$id", SqliteValues.FromGuid(pageId))
            .WithParameter("$role", SqliteValues.FromEnum(role))
            .WithParameter("$version", version);

        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    /// <summary>Replaces the recognized text; text the user edited stays.</summary>
    private async Task ReplaceTextAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Guid pageId,
        DerivedPage derived,
        CancellationToken cancellationToken)
    {
        await using var command = connection
            .CreateCommand(
                $"""
                UPDATE page_texts
                SET text = $text, confidence = $confidence, updated_at = $updated
                WHERE page_id = $page AND source <> {UserEdited} AND (text <> $text OR confidence IS NOT $confidence);
                """,
                transaction)
            .WithParameter("$page", SqliteValues.FromGuid(pageId))
            .WithParameter("$text", derived.Text)
            .WithParameter("$confidence", derived.Confidence)
            .WithParameter("$updated", SqliteValues.FromTimestamp(timeProvider.GetUtcNow()));

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static OutdatedPage Map(SqliteDataReader reader)
    {
        return new OutdatedPage(reader.GetGuidValue(0), reader.GetGuidValue(1));
    }
}
