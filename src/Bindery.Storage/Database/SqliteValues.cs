namespace Bindery.Storage.Database;

/// <summary>
/// Conversions from .NET values to the representation stored in the database.
/// </summary>
internal static class SqliteValues
{
    public static string FromGuid(Guid value) => value.ToString("D");

    public static object FromNullableGuid(Guid? value) => value is { } guid ? FromGuid(guid) : DBNull.Value;

    public static long FromTimestamp(DateTimeOffset value) => value.ToUnixTimeMilliseconds();

    public static int FromEnum<TEnum>(TEnum value)
        where TEnum : struct, Enum
    {
        return Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);
    }
}
