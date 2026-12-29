using Microsoft.Data.Sqlite;

namespace Bindery.Storage.Database;

/// <summary>
/// Reads values in the representation written by <see cref="SqliteValues"/>.
/// </summary>
internal static class SqliteDataReaderExtensions
{
    public static Guid GetGuidValue(this SqliteDataReader reader, int ordinal)
    {
        return Guid.Parse(reader.GetString(ordinal));
    }

    public static Guid? GetNullableGuid(this SqliteDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : reader.GetGuidValue(ordinal);
    }

    public static string? GetNullableString(this SqliteDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
    }

    public static double? GetNullableDouble(this SqliteDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : reader.GetDouble(ordinal);
    }

    public static DateTimeOffset GetTimestamp(this SqliteDataReader reader, int ordinal)
    {
        return DateTimeOffset.FromUnixTimeMilliseconds(reader.GetInt64(ordinal));
    }
}
