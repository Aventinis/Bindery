using System.Globalization;
using Microsoft.Data.Sqlite;

namespace Bindery.Storage.Database;

/// <summary>
/// Small helpers that keep the repositories free of ADO.NET boilerplate.
/// </summary>
internal static class SqliteCommandExtensions
{
    public static SqliteCommand CreateCommand(
        this SqliteConnection connection,
        string sql,
        SqliteTransaction? transaction = null)
    {
        var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Transaction = transaction;

        return command;
    }

    public static SqliteCommand WithParameter(this SqliteCommand command, string name, object? value)
    {
        command.Parameters.AddWithValue(name, value ?? DBNull.Value);

        return command;
    }

    public static async Task<long> ExecuteInt64Async(this SqliteCommand command, CancellationToken cancellationToken)
    {
        var result = await command.ExecuteScalarAsync(cancellationToken);

        return Convert.ToInt64(result, CultureInfo.InvariantCulture);
    }

    public static async Task<T?> ReadSingleOrDefaultAsync<T>(
        this SqliteCommand command,
        Func<SqliteDataReader, T> map,
        CancellationToken cancellationToken)
        where T : class
    {
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        return await reader.ReadAsync(cancellationToken) ? map(reader) : null;
    }

    public static async Task<IReadOnlyList<T>> ReadAllAsync<T>(
        this SqliteCommand command,
        Func<SqliteDataReader, T> map,
        CancellationToken cancellationToken)
    {
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var items = new List<T>();

        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(map(reader));
        }

        return items;
    }
}
