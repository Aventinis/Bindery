using System.Globalization;
using Microsoft.Data.Sqlite;

namespace Bindery.Storage.Database;

/// <summary>
/// Brings the database schema up to date. The current version is kept in <c>PRAGMA user_version</c>;
/// each pending migration runs in its own transaction.
/// </summary>
internal sealed class SchemaMigrator
{
    private readonly IReadOnlyList<Migration> _migrations;

    public SchemaMigrator(IReadOnlyList<Migration> migrations)
    {
        for (var index = 0; index < migrations.Count; index++)
        {
            if (migrations[index].Version != index + 1)
            {
                throw new ArgumentException("Migrations must be numbered 1, 2, 3, … without gaps.", nameof(migrations));
            }
        }

        _migrations = migrations;
    }

    /// <summary>The schema version after all migrations have been applied.</summary>
    public int LatestVersion => _migrations.Count;

    public async Task MigrateAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        // Write-ahead logging survives crashes better and lets readers and one writer work in parallel.
        // The setting is stored in the database file.
        await ExecuteAsync(connection, null, "PRAGMA journal_mode = WAL;", cancellationToken);

        var currentVersion = await GetVersionAsync(connection, cancellationToken);

        if (currentVersion > LatestVersion)
        {
            throw new InvalidOperationException(
                $"The database has schema version {currentVersion}, but this app only supports up to {LatestVersion}.");
        }

        foreach (var migration in _migrations.Skip(currentVersion))
        {
            await ApplyAsync(connection, migration, cancellationToken);
        }
    }

    public static async Task<int> GetVersionAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA user_version;";

        var result = await command.ExecuteScalarAsync(cancellationToken);

        return Convert.ToInt32(result, CultureInfo.InvariantCulture);
    }

    private static async Task ApplyAsync(SqliteConnection connection, Migration migration, CancellationToken cancellationToken)
    {
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            await ExecuteAsync(connection, transaction, migration.Sql, cancellationToken);

            // PRAGMA does not accept parameters; the version is an integer we control.
            var setVersion = string.Create(CultureInfo.InvariantCulture, $"PRAGMA user_version = {migration.Version};");
            await ExecuteAsync(connection, transaction, setVersion, cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            throw new InvalidOperationException(
                $"Database migration {migration.Version} ({migration.Name}) failed.",
                exception);
        }
    }

    private static async Task ExecuteAsync(
        SqliteConnection connection,
        SqliteTransaction? transaction,
        string sql,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;

        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
