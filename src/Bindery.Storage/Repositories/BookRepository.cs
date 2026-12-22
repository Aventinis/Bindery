using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Storage.Database;
using Microsoft.Data.Sqlite;

namespace Bindery.Storage.Repositories;

/// <inheritdoc cref="IBookRepository"/>
internal sealed class BookRepository(
    SqliteConnectionFactory connections,
    IBookFileStore files,
    TimeProvider timeProvider) : IBookRepository
{
    private const string Columns = "id, title, author, language, status, cover_page_id, created_at, updated_at";

    public async Task<Book> CreateAsync(string title, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        var now = timeProvider.GetUtcNow();
        var book = new Book(Guid.CreateVersion7(now), title, null, null, BookStatus.Scanning, null, now, now);

        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection
            .CreateCommand($"INSERT INTO books ({Columns}) VALUES ($id, $title, $author, $language, $status, $cover, $created, $updated);")
            .WithParameter("$created", SqliteValues.FromTimestamp(book.CreatedAt));
        AddWritableParameters(command, book);

        await command.ExecuteNonQueryAsync(cancellationToken);

        return book;
    }

    public async Task<Book?> GetAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection
            .CreateCommand($"SELECT {Columns} FROM books WHERE id = $id;")
            .WithParameter("$id", SqliteValues.FromGuid(bookId));

        return await command.ReadSingleOrDefaultAsync(Map, cancellationToken);
    }

    public async Task<IReadOnlyList<Book>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand($"SELECT {Columns} FROM books ORDER BY updated_at DESC, id;");

        return await command.ReadAllAsync(Map, cancellationToken);
    }

    public async Task<Book> UpdateAsync(Book book, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentException.ThrowIfNullOrWhiteSpace(book.Title, nameof(book));

        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        var stored = await GetAsync(connection, transaction, book.Id, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Book), book.Id);

        if (book.CoverPageId is { } coverPageId)
        {
            await EnsurePageBelongsToBookAsync(connection, transaction, coverPageId, book.Id, cancellationToken);
        }

        var updated = book with { CreatedAt = stored.CreatedAt, UpdatedAt = timeProvider.GetUtcNow() };

        await using var command = connection.CreateCommand(
            """
            UPDATE books
            SET title = $title, author = $author, language = $language, status = $status,
                cover_page_id = $cover, updated_at = $updated
            WHERE id = $id;
            """,
            transaction);
        AddWritableParameters(command, updated);
        await command.ExecuteNonQueryAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return updated;
    }

    public async Task<bool> DeleteAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        int deletedRows;

        await using (var connection = await connections.OpenAsync(cancellationToken))
        {
            // Captures, pages, texts and chapters are removed by ON DELETE CASCADE.
            await using var command = connection
                .CreateCommand("DELETE FROM books WHERE id = $id;")
                .WithParameter("$id", SqliteValues.FromGuid(bookId));

            deletedRows = await command.ExecuteNonQueryAsync(cancellationToken);
        }

        // Files go after the rows: a crash in between leaves an orphaned directory, never a book without files.
        files.DeleteBookFiles(bookId);

        return deletedRows > 0;
    }

    private static async Task<Book?> GetAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Guid bookId,
        CancellationToken cancellationToken)
    {
        await using var command = connection
            .CreateCommand($"SELECT {Columns} FROM books WHERE id = $id;", transaction)
            .WithParameter("$id", SqliteValues.FromGuid(bookId));

        return await command.ReadSingleOrDefaultAsync(Map, cancellationToken);
    }

    private static async Task EnsurePageBelongsToBookAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Guid pageId,
        Guid bookId,
        CancellationToken cancellationToken)
    {
        await using var command = connection
            .CreateCommand("SELECT COUNT(*) FROM pages WHERE id = $page AND book_id = $book;", transaction)
            .WithParameter("$page", SqliteValues.FromGuid(pageId))
            .WithParameter("$book", SqliteValues.FromGuid(bookId));

        if (await command.ExecuteInt64Async(cancellationToken) == 0)
        {
            throw new ArgumentException($"Page '{pageId}' does not belong to book '{bookId}'.", "book");
        }
    }

    private static void AddWritableParameters(SqliteCommand command, Book book)
    {
        command
            .WithParameter("$id", SqliteValues.FromGuid(book.Id))
            .WithParameter("$title", book.Title)
            .WithParameter("$author", book.Author)
            .WithParameter("$language", book.Language)
            .WithParameter("$status", SqliteValues.FromEnum(book.Status))
            .WithParameter("$cover", SqliteValues.FromNullableGuid(book.CoverPageId))
            .WithParameter("$updated", SqliteValues.FromTimestamp(book.UpdatedAt));
    }

    private static Book Map(SqliteDataReader reader)
    {
        return new Book(
            reader.GetGuidValue(0),
            reader.GetString(1),
            reader.GetNullableString(2),
            reader.GetNullableString(3),
            (BookStatus)reader.GetInt32(4),
            reader.GetNullableGuid(5),
            reader.GetTimestamp(6),
            reader.GetTimestamp(7));
    }
}
