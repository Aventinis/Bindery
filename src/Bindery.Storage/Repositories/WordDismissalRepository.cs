using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Storage.Database;
using Microsoft.Data.Sqlite;

namespace Bindery.Storage.Repositories;

/// <inheritdoc cref="IWordDismissalRepository"/>
internal sealed class WordDismissalRepository(SqliteConnectionFactory connections) : IWordDismissalRepository
{
    public async Task<IReadOnlyList<string>> GetByBookAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection
            .CreateCommand("SELECT word FROM word_dismissals WHERE book_id = $book ORDER BY word;")
            .WithParameter("$book", SqliteValues.FromGuid(bookId));

        return await command.ReadAllAsync(reader => reader.GetString(0), cancellationToken);
    }

    public async Task AddAsync(Guid bookId, string word, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(word);

        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        await EnsureBookExistsAsync(connection, transaction, bookId, cancellationToken);

        await using var command = connection
            .CreateCommand("INSERT OR IGNORE INTO word_dismissals (book_id, word) VALUES ($book, $word);", transaction)
            .WithParameter("$book", SqliteValues.FromGuid(bookId))
            .WithParameter("$word", word.Trim());

        await command.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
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
}
