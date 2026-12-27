using Bindery.Core.Models;
using Bindery.Core.Reading;
using Bindery.Core.Storage;
using Bindery.Storage.Database;
using Microsoft.Data.Sqlite;

namespace Bindery.Storage.Repositories;

/// <inheritdoc cref="IReadingPositionRepository"/>
internal sealed class ReadingPositionRepository(
    SqliteConnectionFactory connections,
    TimeProvider timeProvider) : IReadingPositionRepository
{
    public async Task<ReadingPosition?> GetAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection
            .CreateCommand("SELECT book_id, paragraph, char_offset, progress FROM reading_positions WHERE book_id = $book;")
            .WithParameter("$book", SqliteValues.FromGuid(bookId));

        return await command.ReadSingleOrDefaultAsync(Map, cancellationToken);
    }

    public async Task SetAsync(ReadingPosition position, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(position);
        Validate(position);

        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        await EnsureBookExistsAsync(connection, transaction, position.BookId, cancellationToken);

        await using var command = connection
            .CreateCommand(
                """
                INSERT INTO reading_positions (book_id, paragraph, char_offset, progress, updated_at)
                VALUES ($book, $paragraph, $offset, $progress, $updated)
                ON CONFLICT (book_id) DO UPDATE SET
                    paragraph = excluded.paragraph,
                    char_offset = excluded.char_offset,
                    progress = excluded.progress,
                    updated_at = excluded.updated_at;
                """,
                transaction)
            .WithParameter("$book", SqliteValues.FromGuid(position.BookId))
            .WithParameter("$paragraph", position.Paragraph)
            .WithParameter("$offset", position.Offset)
            .WithParameter("$progress", position.Progress)
            .WithParameter("$updated", SqliteValues.FromTimestamp(timeProvider.GetUtcNow()));

        await command.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static void Validate(ReadingPosition position)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(position.Paragraph, nameof(position));
        ArgumentOutOfRangeException.ThrowIfNegative(position.Offset, nameof(position));

        if (position.Progress is not (>= 0 and <= 1))
        {
            throw new ArgumentOutOfRangeException(nameof(position), position.Progress, "The progress must be between 0 and 1.");
        }
    }

    private static async Task EnsureBookExistsAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Guid bookId,
        CancellationToken cancellationToken)
    {
        await using var command = connection
            .CreateCommand("SELECT COUNT(*) FROM books WHERE id = $book;", transaction)
            .WithParameter("$book", SqliteValues.FromGuid(bookId));

        if (await command.ExecuteInt64Async(cancellationToken) == 0)
        {
            throw new EntityNotFoundException(nameof(Book), bookId);
        }
    }

    private static ReadingPosition Map(SqliteDataReader reader)
    {
        return new ReadingPosition(reader.GetGuidValue(0), reader.GetInt32(1), reader.GetInt32(2), reader.GetDouble(3));
    }
}
