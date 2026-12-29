using Bindery.Core.Models;
using Bindery.Core.Splitting;
using Bindery.Core.Storage;
using Bindery.Storage.Database;
using Microsoft.Data.Sqlite;

namespace Bindery.Storage.Repositories;

/// <inheritdoc cref="ICaptureSplitRepository"/>
internal sealed class CaptureSplitRepository(
    SqliteConnectionFactory connections,
    TimeProvider timeProvider) : ICaptureSplitRepository
{
    public async Task<CaptureSplit?> GetAsync(Guid captureId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection
            .CreateCommand("SELECT capture_id, split_x, source, confidence FROM capture_splits WHERE capture_id = $capture;")
            .WithParameter("$capture", SqliteValues.FromGuid(captureId));

        return await command.ReadSingleOrDefaultAsync(Map, cancellationToken);
    }

    public async Task SetAsync(CaptureSplit split, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(split);
        Validate(split);

        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        await EnsureCaptureExistsAsync(connection, transaction, split.CaptureId, cancellationToken);

        await using var command = connection
            .CreateCommand(
                """
                INSERT INTO capture_splits (capture_id, split_x, source, confidence, updated_at)
                VALUES ($capture, $x, $source, $confidence, $updated)
                ON CONFLICT (capture_id) DO UPDATE SET
                    split_x = excluded.split_x,
                    source = excluded.source,
                    confidence = excluded.confidence,
                    updated_at = excluded.updated_at;
                """,
                transaction)
            .WithParameter("$capture", SqliteValues.FromGuid(split.CaptureId))
            .WithParameter("$x", split.SplitX)
            .WithParameter("$source", SqliteValues.FromEnum(split.Source))
            .WithParameter("$confidence", split.Confidence)
            .WithParameter("$updated", SqliteValues.FromTimestamp(timeProvider.GetUtcNow()));

        await command.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static void Validate(CaptureSplit split)
    {
        if (split.SplitX is not (>= 0 and <= 1))
        {
            throw new ArgumentOutOfRangeException(nameof(split), split.SplitX, "The split position must be between 0 and 1.");
        }

        if (split.Confidence is < 0 or > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(split), split.Confidence, "The confidence must be between 0 and 1.");
        }
    }

    private static async Task EnsureCaptureExistsAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Guid captureId,
        CancellationToken cancellationToken)
    {
        await using var command = connection
            .CreateCommand("SELECT COUNT(*) FROM captures WHERE id = $capture;", transaction)
            .WithParameter("$capture", SqliteValues.FromGuid(captureId));

        if (await command.ExecuteInt64Async(cancellationToken) == 0)
        {
            throw new EntityNotFoundException(nameof(ScanCapture), captureId);
        }
    }

    private static CaptureSplit Map(SqliteDataReader reader)
    {
        return new CaptureSplit(
            reader.GetGuidValue(0),
            reader.GetDouble(1),
            (SplitSource)reader.GetInt32(2),
            reader.GetNullableDouble(3));
    }
}
