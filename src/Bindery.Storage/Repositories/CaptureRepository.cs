using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Storage.Database;
using Microsoft.Data.Sqlite;

namespace Bindery.Storage.Repositories;

/// <inheritdoc cref="ICaptureRepository"/>
internal sealed class CaptureRepository(
    SqliteConnectionFactory connections,
    IBookFileStore files,
    TimeProvider timeProvider) : ICaptureRepository
{
    /// <summary>File extension of capture images.</summary>
    public const string ImageExtension = ".jpg";

    private const string Columns = "id, book_id, position, mode, captured_at";

    public Task<ScanCapture> AppendAsync(
        Guid bookId,
        CaptureMode mode,
        Stream image,
        CancellationToken cancellationToken = default)
    {
        return AddAsync(bookId, position: null, mode, image, cancellationToken);
    }

    public Task<ScanCapture> InsertAsync(
        Guid bookId,
        int position,
        CaptureMode mode,
        Stream image,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(position);

        return AddAsync(bookId, position, mode, image, cancellationToken);
    }

    public async Task<ScanCapture?> GetAsync(Guid captureId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection
            .CreateCommand($"SELECT {Columns} FROM captures WHERE id = $id;")
            .WithParameter("$id", SqliteValues.FromGuid(captureId));

        return await command.ReadSingleOrDefaultAsync(Map, cancellationToken);
    }

    public async Task<IReadOnlyList<ScanCapture>> GetByBookAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection
            .CreateCommand($"SELECT {Columns} FROM captures WHERE book_id = $book ORDER BY position;")
            .WithParameter("$book", SqliteValues.FromGuid(bookId));

        return await command.ReadAllAsync(Map, cancellationToken);
    }

    public async Task MoveAsync(Guid captureId, int newPosition, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        var capture = await GetAsync(connection, transaction, captureId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(ScanCapture), captureId);
        var count = await CountAsync(connection, transaction, capture.BookId, cancellationToken);
        ArgumentOutOfRangeException.ThrowIfNegative(newPosition);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(newPosition, count);

        if (newPosition == capture.Position)
        {
            return;
        }

        var shiftSql = newPosition > capture.Position
            ? "UPDATE captures SET position = position - 1 WHERE book_id = $book AND position > $old AND position <= $new;"
            : "UPDATE captures SET position = position + 1 WHERE book_id = $book AND position >= $new AND position < $old;";

        await using (var shift = connection.CreateCommand(shiftSql, transaction))
        {
            shift
                .WithParameter("$book", SqliteValues.FromGuid(capture.BookId))
                .WithParameter("$old", capture.Position)
                .WithParameter("$new", newPosition);
            await shift.ExecuteNonQueryAsync(cancellationToken);
        }

        await using (var move = connection.CreateCommand("UPDATE captures SET position = $new WHERE id = $id;", transaction))
        {
            move
                .WithParameter("$id", SqliteValues.FromGuid(captureId))
                .WithParameter("$new", newPosition);
            await move.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task ReorderAsync(Guid bookId, IReadOnlyList<Guid> captureIds, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(captureIds);

        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        var current = await GetIdsAsync(connection, transaction, bookId, cancellationToken);

        if (!IsPermutation(current, captureIds))
        {
            throw new ArgumentException("The new order must contain every capture of the book exactly once.", nameof(captureIds));
        }

        for (var position = 0; position < captureIds.Count; position++)
        {
            await using var update = connection.CreateCommand(
                "UPDATE captures SET position = $position WHERE id = $id;",
                transaction);
            update
                .WithParameter("$id", SqliteValues.FromGuid(captureIds[position]))
                .WithParameter("$position", position);
            await update.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task SetModeAsync(Guid captureId, CaptureMode mode, CancellationToken cancellationToken = default)
    {
        ScanCapture capture;
        IReadOnlyList<Guid> pageIds;

        await using (var connection = await connections.OpenAsync(cancellationToken))
        await using (var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken))
        {
            capture = await GetAsync(connection, transaction, captureId, cancellationToken)
                ?? throw new EntityNotFoundException(nameof(ScanCapture), captureId);

            if (capture.Mode == mode)
            {
                return;
            }

            pageIds = await GetPageIdsAsync(connection, transaction, captureId, cancellationToken);
            await UpdateModeAndDropPagesAsync(connection, transaction, captureId, mode, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        // Rows first, files after: a crash in between leaves orphaned page files, never pages without files.
        foreach (var pageId in pageIds)
        {
            files.DeleteFiles(capture.BookId, BookFileKind.Page, pageId);
        }
    }

    public async Task<bool> DeleteAsync(Guid captureId, CancellationToken cancellationToken = default)
    {
        ScanCapture? capture;
        IReadOnlyList<Guid> pageIds;

        await using (var connection = await connections.OpenAsync(cancellationToken))
        await using (var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken))
        {
            capture = await GetAsync(connection, transaction, captureId, cancellationToken);

            if (capture is null)
            {
                return false;
            }

            pageIds = await GetPageIdsAsync(connection, transaction, captureId, cancellationToken);
            await DeleteRowAndCloseGapAsync(connection, transaction, capture, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        DeleteFiles(capture, pageIds);

        return true;
    }

    private async Task<ScanCapture> AddAsync(
        Guid bookId,
        int? position,
        CaptureMode mode,
        Stream image,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(image);
        await EnsureBookExistsAsync(bookId, cancellationToken);

        var now = timeProvider.GetUtcNow();
        var capture = new ScanCapture(Guid.CreateVersion7(now), bookId, 0, mode, now);

        // The image is stored first: a crash before the row exists leaves an orphaned file, never a
        // capture without an image.
        await files.WriteFileAsync(bookId, BookFileKind.Capture, capture.Id, ImageExtension, image, cancellationToken);

        try
        {
            return await InsertRowAsync(capture, position, cancellationToken);
        }
        catch
        {
            files.DeleteFiles(bookId, BookFileKind.Capture, capture.Id);
            throw;
        }
    }

    private async Task<ScanCapture> InsertRowAsync(ScanCapture capture, int? position, CancellationToken cancellationToken)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        var count = await CountAsync(connection, transaction, capture.BookId, cancellationToken);
        var target = position ?? count;
        ArgumentOutOfRangeException.ThrowIfGreaterThan(target, count, nameof(position));

        await using (var shift = connection.CreateCommand(
            "UPDATE captures SET position = position + 1 WHERE book_id = $book AND position >= $position;",
            transaction))
        {
            shift
                .WithParameter("$book", SqliteValues.FromGuid(capture.BookId))
                .WithParameter("$position", target);
            await shift.ExecuteNonQueryAsync(cancellationToken);
        }

        var stored = capture with { Position = target };

        await using (var insert = connection.CreateCommand(
            $"INSERT INTO captures ({Columns}) VALUES ($id, $book, $position, $mode, $captured);",
            transaction))
        {
            insert
                .WithParameter("$id", SqliteValues.FromGuid(stored.Id))
                .WithParameter("$book", SqliteValues.FromGuid(stored.BookId))
                .WithParameter("$position", stored.Position)
                .WithParameter("$mode", SqliteValues.FromEnum(stored.Mode))
                .WithParameter("$captured", SqliteValues.FromTimestamp(stored.CapturedAt));
            await insert.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);

        return stored;
    }

    private async Task EnsureBookExistsAsync(Guid bookId, CancellationToken cancellationToken)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection
            .CreateCommand("SELECT COUNT(*) FROM books WHERE id = $book;")
            .WithParameter("$book", SqliteValues.FromGuid(bookId));

        if (await command.ExecuteInt64Async(cancellationToken) == 0)
        {
            throw new EntityNotFoundException(nameof(Book), bookId);
        }
    }

    private static async Task UpdateModeAndDropPagesAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Guid captureId,
        CaptureMode mode,
        CancellationToken cancellationToken)
    {
        await using (var update = connection.CreateCommand("UPDATE captures SET mode = $mode WHERE id = $id;", transaction))
        {
            update
                .WithParameter("$id", SqliteValues.FromGuid(captureId))
                .WithParameter("$mode", SqliteValues.FromEnum(mode));
            await update.ExecuteNonQueryAsync(cancellationToken);
        }

        // Texts and chapters of the pages are removed by ON DELETE CASCADE.
        await using var delete = connection.CreateCommand("DELETE FROM pages WHERE capture_id = $id;", transaction);
        delete.WithParameter("$id", SqliteValues.FromGuid(captureId));
        await delete.ExecuteNonQueryAsync(cancellationToken);
    }

    private static bool IsPermutation(IReadOnlyList<Guid> current, IReadOnlyList<Guid> requested)
    {
        var requestedSet = requested.ToHashSet();

        return requested.Count == current.Count
            && requestedSet.Count == requested.Count
            && requestedSet.SetEquals(current);
    }

    private static async Task<IReadOnlyList<Guid>> GetIdsAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Guid bookId,
        CancellationToken cancellationToken)
    {
        await using var command = connection
            .CreateCommand("SELECT id FROM captures WHERE book_id = $book;", transaction)
            .WithParameter("$book", SqliteValues.FromGuid(bookId));

        return await command.ReadAllAsync(reader => reader.GetGuidValue(0), cancellationToken);
    }

    private static async Task DeleteRowAndCloseGapAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        ScanCapture capture,
        CancellationToken cancellationToken)
    {
        // Pages, their texts and chapters starting on them are removed by ON DELETE CASCADE.
        await using (var delete = connection.CreateCommand("DELETE FROM captures WHERE id = $id;", transaction))
        {
            delete.WithParameter("$id", SqliteValues.FromGuid(capture.Id));
            await delete.ExecuteNonQueryAsync(cancellationToken);
        }

        await using var shift = connection.CreateCommand(
            "UPDATE captures SET position = position - 1 WHERE book_id = $book AND position > $position;",
            transaction);
        shift
            .WithParameter("$book", SqliteValues.FromGuid(capture.BookId))
            .WithParameter("$position", capture.Position);
        await shift.ExecuteNonQueryAsync(cancellationToken);
    }

    private void DeleteFiles(ScanCapture capture, IReadOnlyList<Guid> pageIds)
    {
        files.DeleteFiles(capture.BookId, BookFileKind.Capture, capture.Id);
        files.DeleteFiles(capture.BookId, BookFileKind.Thumbnail, capture.Id);

        foreach (var pageId in pageIds)
        {
            files.DeleteFiles(capture.BookId, BookFileKind.Page, pageId);
        }
    }

    private static async Task<ScanCapture?> GetAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Guid captureId,
        CancellationToken cancellationToken)
    {
        await using var command = connection
            .CreateCommand($"SELECT {Columns} FROM captures WHERE id = $id;", transaction)
            .WithParameter("$id", SqliteValues.FromGuid(captureId));

        return await command.ReadSingleOrDefaultAsync(Map, cancellationToken);
    }

    private static async Task<int> CountAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Guid bookId,
        CancellationToken cancellationToken)
    {
        await using var command = connection
            .CreateCommand("SELECT COUNT(*) FROM captures WHERE book_id = $book;", transaction)
            .WithParameter("$book", SqliteValues.FromGuid(bookId));

        return (int)await command.ExecuteInt64Async(cancellationToken);
    }

    private static async Task<IReadOnlyList<Guid>> GetPageIdsAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Guid captureId,
        CancellationToken cancellationToken)
    {
        await using var command = connection
            .CreateCommand("SELECT id FROM pages WHERE capture_id = $capture;", transaction)
            .WithParameter("$capture", SqliteValues.FromGuid(captureId));

        return await command.ReadAllAsync(reader => reader.GetGuidValue(0), cancellationToken);
    }

    internal static ScanCapture Map(SqliteDataReader reader)
    {
        return new ScanCapture(
            reader.GetGuidValue(0),
            reader.GetGuidValue(1),
            reader.GetInt32(2),
            (CaptureMode)reader.GetInt32(3),
            reader.GetTimestamp(4));
    }
}
