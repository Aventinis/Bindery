using Microsoft.Data.Sqlite;

namespace Bindery.Storage.Database;

/// <summary>
/// Opens connections to the Bindery database. The schema is migrated once, before the first connection
/// is handed out.
/// </summary>
internal sealed class SqliteConnectionFactory
{
    private const int BusyTimeoutSeconds = 30;

    private readonly StorageOptions _options;
    private readonly SchemaMigrator _migrator;
    private readonly string _connectionString;
    private readonly SemaphoreSlim _initializationLock = new(1, 1);
    private volatile bool _initialized;

    public SqliteConnectionFactory(StorageOptions options, SchemaMigrator migrator)
    {
        _options = options;
        _migrator = migrator;
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = options.DatabasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            ForeignKeys = true,
            Pooling = true,
            DefaultTimeout = BusyTimeoutSeconds,
        }.ToString();
    }

    /// <summary>Opens a connection with foreign keys enabled. The caller disposes it.</summary>
    public async Task<SqliteConnection> OpenAsync(CancellationToken cancellationToken)
    {
        await EnsureInitializedAsync(cancellationToken);

        return await OpenConnectionAsync(cancellationToken);
    }

    private async Task EnsureInitializedAsync(CancellationToken cancellationToken)
    {
        if (_initialized)
        {
            return;
        }

        await _initializationLock.WaitAsync(cancellationToken);

        try
        {
            if (_initialized)
            {
                return;
            }

            Directory.CreateDirectory(_options.RootDirectory);

            await using var connection = await OpenConnectionAsync(cancellationToken);
            await _migrator.MigrateAsync(connection, cancellationToken);

            _initialized = true;
        }
        finally
        {
            _initializationLock.Release();
        }
    }

    private async Task<SqliteConnection> OpenConnectionAsync(CancellationToken cancellationToken)
    {
        var connection = new SqliteConnection(_connectionString);

        try
        {
            await connection.OpenAsync(cancellationToken);

            return connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }
}
