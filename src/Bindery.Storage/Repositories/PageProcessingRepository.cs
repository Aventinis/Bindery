using Bindery.Core.Models;
using Bindery.Core.Processing;
using Bindery.Core.Storage;
using Bindery.Storage.Database;
using Microsoft.Data.Sqlite;

namespace Bindery.Storage.Repositories;

/// <inheritdoc cref="IPageProcessingRepository"/>
internal sealed class PageProcessingRepository(
    SqliteConnectionFactory connections,
    TimeProvider timeProvider) : IPageProcessingRepository
{
    private const int Pending = (int)PageProcessingState.Pending;
    private const int Processing = (int)PageProcessingState.Processing;
    private const int Completed = (int)PageProcessingState.Completed;
    private const int Failed = (int)PageProcessingState.Failed;
    private const int UserEdited = (int)PageTextSource.UserEdited;
    private const int SuggestedRole = (int)PageRoleSource.Suggested;

    /// <summary>The page columns in the order <see cref="PageRepository.Map"/> reads them; RETURNING allows no alias.</summary>
    private const string ReturnedColumns =
        "id, book_id, capture_id, side, processing_state, processing_error, role, role_source";

    public async Task<int> ResetInterruptedAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand(
            $"UPDATE pages SET processing_state = {Pending}, processing_error = NULL WHERE processing_state = {Processing};");

        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<Page?> ClaimNextAsync(Guid? preferredBookId, CancellationToken cancellationToken = default)
    {
        // One statement, so two workers can never claim the same page. Reading order is capture position,
        // then side; books without preference go oldest first.
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection
            .CreateCommand(
                $"""
                UPDATE pages SET processing_state = {Processing}, processing_error = NULL
                WHERE id = (
                    SELECT next.id
                    FROM pages next
                    JOIN captures c ON c.id = next.capture_id
                    JOIN books b ON b.id = next.book_id
                    WHERE next.processing_state = {Pending}
                    ORDER BY next.book_id IS $preferred DESC, b.created_at, b.id, c.position, next.side
                    LIMIT 1)
                RETURNING {ReturnedColumns};
                """)
            .WithParameter("$preferred", SqliteValues.FromNullableGuid(preferredBookId));

        return await command.ReadSingleOrDefaultAsync(PageRepository.Map, cancellationToken);
    }

    public async Task<bool> CompleteAsync(
        Guid pageId,
        PageRecognition recognition,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(recognition);
        ArgumentNullException.ThrowIfNull(recognition.Text, nameof(recognition));
        ArgumentNullException.ThrowIfNull(recognition.Layout, nameof(recognition));

        if (recognition.Confidence is < 0 or > 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(recognition),
                recognition.Confidence,
                "Confidence must be between 0 and 1.");
        }

        if (!Enum.IsDefined(recognition.SuggestedRole))
        {
            throw new ArgumentOutOfRangeException(nameof(recognition), recognition.SuggestedRole, "Unknown page role.");
        }

        if (recognition.PictureVersion < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(recognition),
                recognition.PictureVersion,
                "The picture version cannot be negative.");
        }

        if (recognition.DerivationVersion < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(recognition),
                recognition.DerivationVersion,
                "The derivation version cannot be negative.");
        }

        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        if (!await TransitionAsync(connection, transaction, pageId, Completed, error: null, cancellationToken))
        {
            return false;
        }

        var updatedAt = SqliteValues.FromTimestamp(timeProvider.GetUtcNow());

        await SaveTextAsync(connection, transaction, pageId, recognition, updatedAt, cancellationToken);
        await PageLayoutRepository.SaveAsync(connection, transaction, pageId, recognition.Layout, updatedAt, cancellationToken);
        await StoreDerivationAsync(connection, transaction, pageId, recognition, cancellationToken);

        if (recognition.Pictures is { } pictures)
        {
            await PagePictureRepository.SaveAsync(connection, transaction, pageId, pictures, recognition.PictureVersion, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);

        return true;
    }

    public async Task<bool> FailAsync(Guid pageId, string error, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(error);

        await using var connection = await connections.OpenAsync(cancellationToken);

        return await TransitionAsync(connection, transaction: null, pageId, Failed, error, cancellationToken);
    }

    public async Task<int> RetryFailedAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection
            .CreateCommand(
                $"""
                UPDATE pages SET processing_state = {Pending}, processing_error = NULL
                WHERE book_id = $book AND processing_state = {Failed};
                """)
            .WithParameter("$book", SqliteValues.FromGuid(bookId));

        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<BookProcessingProgress> GetProgressAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection
            .CreateCommand(
                $"""
                SELECT COUNT(*),
                       COALESCE(SUM(processing_state = {Completed}), 0),
                       COALESCE(SUM(processing_state = {Failed}), 0)
                FROM pages
                WHERE book_id = $book;
                """)
            .WithParameter("$book", SqliteValues.FromGuid(bookId));

        var progress = await command.ReadSingleOrDefaultAsync(MapProgress, cancellationToken);

        return progress ?? BookProcessingProgress.None;
    }

    public async Task<IReadOnlyList<ScanCapture>> GetCapturesWithoutPagesAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand(
            """
            SELECT c.id, c.book_id, c.position, c.mode, c.captured_at
            FROM captures c
            JOIN books b ON b.id = c.book_id
            WHERE NOT EXISTS (SELECT 1 FROM pages p WHERE p.capture_id = c.id)
            ORDER BY b.created_at, b.id, c.position;
            """);

        return await command.ReadAllAsync(CaptureRepository.Map, cancellationToken);
    }

    /// <summary>Stores the recognized text, unless the user corrected it: their text wins over a new run.</summary>
    private static async Task SaveTextAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Guid pageId,
        PageRecognition recognition,
        long updatedAt,
        CancellationToken cancellationToken)
    {
        await using var command = connection
            .CreateCommand(
                $"""
                INSERT INTO page_texts (page_id, text, source, confidence, updated_at)
                VALUES ($page, $text, {(int)PageTextSource.Ocr}, $confidence, $updated)
                ON CONFLICT (page_id) DO UPDATE SET
                    text = excluded.text,
                    source = excluded.source,
                    confidence = excluded.confidence,
                    updated_at = excluded.updated_at
                WHERE page_texts.source <> {UserEdited};
                """,
                transaction)
            .WithParameter("$page", SqliteValues.FromGuid(pageId))
            .WithParameter("$text", recognition.Text)
            .WithParameter("$confidence", recognition.Confidence)
            .WithParameter("$updated", updatedAt);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>
    /// Replaces a suggested role with the new suggestion (a role the user chose stays) and records the version of
    /// the rules that derived text and role.
    /// </summary>
    private static async Task StoreDerivationAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Guid pageId,
        PageRecognition recognition,
        CancellationToken cancellationToken)
    {
        await using var command = connection
            .CreateCommand(
                $"""
                UPDATE pages
                SET role = CASE WHEN role_source = {SuggestedRole} THEN $role ELSE role END,
                    derivation_version = $version
                WHERE id = $id;
                """,
                transaction)
            .WithParameter("$id", SqliteValues.FromGuid(pageId))
            .WithParameter("$role", SqliteValues.FromEnum(recognition.SuggestedRole))
            .WithParameter("$version", recognition.DerivationVersion);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>Moves a page from processing to <paramref name="state"/>; does nothing in any other state.</summary>
    private static async Task<bool> TransitionAsync(
        SqliteConnection connection,
        SqliteTransaction? transaction,
        Guid pageId,
        int state,
        string? error,
        CancellationToken cancellationToken)
    {
        await using var command = connection
            .CreateCommand(
                $"""
                UPDATE pages SET processing_state = $state, processing_error = $error
                WHERE id = $id AND processing_state = {Processing};
                """,
                transaction)
            .WithParameter("$id", SqliteValues.FromGuid(pageId))
            .WithParameter("$state", state)
            .WithParameter("$error", error);

        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    private static BookProcessingProgress MapProgress(SqliteDataReader reader)
    {
        return new BookProcessingProgress(reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2));
    }
}
