using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Storage.Database;
using Microsoft.Data.Sqlite;

namespace Bindery.Storage.Repositories;

/// <inheritdoc cref="IPageRepository"/>
internal sealed class PageRepository(SqliteConnectionFactory connections, IBookFileStore files) : IPageRepository
{
    private const string Columns =
        "p.id, p.book_id, p.capture_id, p.side, p.processing_state, p.processing_error, p.role, p.role_source";

    public async Task<IReadOnlyList<Page>> SetPagesForCaptureAsync(
        Guid captureId,
        IReadOnlyCollection<PageSide> sides,
        CancellationToken cancellationToken = default)
    {
        var requestedSides = ValidateSides(sides);

        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        var bookId = await GetBookIdOfCaptureAsync(connection, transaction, captureId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(ScanCapture), captureId);
        var existing = await GetByCaptureAsync(connection, transaction, captureId, cancellationToken);
        var removed = existing.Where(page => !requestedSides.Contains(page.Side)).ToList();
        var addedSides = requestedSides.Except(existing.Select(page => page.Side));

        foreach (var page in removed)
        {
            await ExecuteAsync(connection, transaction, "DELETE FROM pages WHERE id = $id;", page.Id, cancellationToken);
        }

        // Kept pages are re-cut from the capture, so they have to be processed again.
        await ExecuteAsync(
            connection,
            transaction,
            "UPDATE pages SET processing_state = 0, processing_error = NULL WHERE capture_id = $id;",
            captureId,
            cancellationToken);

        foreach (var side in addedSides)
        {
            await InsertAsync(connection, transaction, bookId, captureId, side, cancellationToken);
        }

        var pages = await GetByCaptureAsync(connection, transaction, captureId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        foreach (var page in removed)
        {
            files.DeleteFiles(bookId, BookFileKind.Page, page.Id);
        }

        return pages;
    }

    public async Task<Page?> GetAsync(Guid pageId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection
            .CreateCommand($"SELECT {Columns} FROM pages p WHERE p.id = $id;")
            .WithParameter("$id", SqliteValues.FromGuid(pageId));

        return await command.ReadSingleOrDefaultAsync(Map, cancellationToken);
    }

    public async Task<IReadOnlyList<Page>> GetByBookAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection
            .CreateCommand(
                $"""
                SELECT {Columns}
                FROM pages p
                JOIN captures c ON c.id = p.capture_id
                WHERE p.book_id = $book
                ORDER BY c.position, p.side;
                """)
            .WithParameter("$book", SqliteValues.FromGuid(bookId));

        return await command.ReadAllAsync(Map, cancellationToken);
    }

    public async Task<IReadOnlyList<Page>> GetByCaptureAsync(Guid captureId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);

        return await GetByCaptureAsync(connection, transaction: null, captureId, cancellationToken);
    }

    public async Task SetRoleAsync(Guid pageId, PageRole role, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(role))
        {
            throw new ArgumentOutOfRangeException(nameof(role), role, "Unknown page role.");
        }

        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection
            .CreateCommand("UPDATE pages SET role = $role, role_source = $source WHERE id = $id;")
            .WithParameter("$id", SqliteValues.FromGuid(pageId))
            .WithParameter("$role", SqliteValues.FromEnum(role))
            .WithParameter("$source", SqliteValues.FromEnum(PageRoleSource.User));

        if (await command.ExecuteNonQueryAsync(cancellationToken) == 0)
        {
            throw new EntityNotFoundException(nameof(Page), pageId);
        }
    }

    public async Task UpdateProcessingStateAsync(
        Guid pageId,
        PageProcessingState state,
        string? error = null,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection
            .CreateCommand("UPDATE pages SET processing_state = $state, processing_error = $error WHERE id = $id;")
            .WithParameter("$id", SqliteValues.FromGuid(pageId))
            .WithParameter("$state", SqliteValues.FromEnum(state))
            .WithParameter("$error", error);

        if (await command.ExecuteNonQueryAsync(cancellationToken) == 0)
        {
            throw new EntityNotFoundException(nameof(Page), pageId);
        }
    }

    private static HashSet<PageSide> ValidateSides(IReadOnlyCollection<PageSide> sides)
    {
        ArgumentNullException.ThrowIfNull(sides);

        var distinct = sides.ToHashSet();
        var isValid = distinct.Count == sides.Count
            && distinct.Count > 0
            && distinct.All(Enum.IsDefined)
            && (!distinct.Contains(PageSide.Single) || distinct.Count == 1);

        if (!isValid)
        {
            throw new ArgumentException(
                "A capture consists of exactly one Single page, or of distinct Left and/or Right pages.",
                nameof(sides));
        }

        return distinct;
    }

    private static async Task<Guid?> GetBookIdOfCaptureAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Guid captureId,
        CancellationToken cancellationToken)
    {
        await using var command = connection
            .CreateCommand("SELECT book_id FROM captures WHERE id = $id;", transaction)
            .WithParameter("$id", SqliteValues.FromGuid(captureId));
        var bookIds = await command.ReadAllAsync(reader => reader.GetGuidValue(0), cancellationToken);

        return bookIds.Count == 0 ? null : bookIds[0];
    }

    private static async Task<IReadOnlyList<Page>> GetByCaptureAsync(
        SqliteConnection connection,
        SqliteTransaction? transaction,
        Guid captureId,
        CancellationToken cancellationToken)
    {
        await using var command = connection
            .CreateCommand($"SELECT {Columns} FROM pages p WHERE p.capture_id = $capture ORDER BY p.side;", transaction)
            .WithParameter("$capture", SqliteValues.FromGuid(captureId));

        return await command.ReadAllAsync(Map, cancellationToken);
    }

    private static async Task InsertAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Guid bookId,
        Guid captureId,
        PageSide side,
        CancellationToken cancellationToken)
    {
        await using var command = connection
            .CreateCommand(
                """
                INSERT INTO pages (id, book_id, capture_id, side, processing_state, processing_error)
                VALUES ($id, $book, $capture, $side, 0, NULL);
                """,
                transaction)
            .WithParameter("$id", SqliteValues.FromGuid(Guid.CreateVersion7()))
            .WithParameter("$book", SqliteValues.FromGuid(bookId))
            .WithParameter("$capture", SqliteValues.FromGuid(captureId))
            .WithParameter("$side", SqliteValues.FromEnum(side));

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task ExecuteAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string sql,
        Guid id,
        CancellationToken cancellationToken)
    {
        await using var command = connection
            .CreateCommand(sql, transaction)
            .WithParameter("$id", SqliteValues.FromGuid(id));

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    internal static Page Map(SqliteDataReader reader)
    {
        return new Page(
            reader.GetGuidValue(0),
            reader.GetGuidValue(1),
            reader.GetGuidValue(2),
            (PageSide)reader.GetInt32(3),
            (PageProcessingState)reader.GetInt32(4),
            reader.GetNullableString(5),
            (PageRole)reader.GetInt32(6),
            (PageRoleSource)reader.GetInt32(7));
    }
}
