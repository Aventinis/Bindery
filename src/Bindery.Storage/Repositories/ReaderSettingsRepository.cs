using Bindery.Core.Reading;
using Bindery.Storage.Database;
using Microsoft.Data.Sqlite;

namespace Bindery.Storage.Repositories;

/// <inheritdoc cref="IReaderSettingsRepository"/>
internal sealed class ReaderSettingsRepository(
    SqliteConnectionFactory connections,
    TimeProvider timeProvider) : IReaderSettingsRepository
{
    /// <summary>The settings are one row; its id is fixed.</summary>
    private const int RowId = 1;

    public async Task<ReaderSettings> GetAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection
            .CreateCommand("SELECT font_size, font, line_spacing, margins, theme FROM reader_settings WHERE id = $id;")
            .WithParameter("$id", RowId);

        return await command.ReadSingleOrDefaultAsync(Map, cancellationToken) ?? ReaderSettings.Default;
    }

    public async Task SetAsync(ReaderSettings settings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);
        Validate(settings);

        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection
            .CreateCommand(
                """
                INSERT INTO reader_settings (id, font_size, font, line_spacing, margins, theme, updated_at)
                VALUES ($id, $size, $font, $spacing, $margins, $theme, $updated)
                ON CONFLICT (id) DO UPDATE SET
                    font_size = excluded.font_size,
                    font = excluded.font,
                    line_spacing = excluded.line_spacing,
                    margins = excluded.margins,
                    theme = excluded.theme,
                    updated_at = excluded.updated_at;
                """)
            .WithParameter("$id", RowId)
            .WithParameter("$size", settings.FontSize)
            .WithParameter("$font", SqliteValues.FromEnum(settings.Font))
            .WithParameter("$spacing", SqliteValues.FromEnum(settings.LineSpacing))
            .WithParameter("$margins", SqliteValues.FromEnum(settings.Margins))
            .WithParameter("$theme", SqliteValues.FromEnum(settings.Theme))
            .WithParameter("$updated", SqliteValues.FromTimestamp(timeProvider.GetUtcNow()));

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static void Validate(ReaderSettings settings)
    {
        if (settings.FontSize is < ReaderSettings.MinFontSize or > ReaderSettings.MaxFontSize)
        {
            throw new ArgumentOutOfRangeException(nameof(settings), settings.FontSize, "The font size is out of range.");
        }

        if (!Enum.IsDefined(settings.Font)
            || !Enum.IsDefined(settings.LineSpacing)
            || !Enum.IsDefined(settings.Margins)
            || !Enum.IsDefined(settings.Theme))
        {
            throw new ArgumentOutOfRangeException(nameof(settings), settings, "A setting has an unknown value.");
        }
    }

    /// <summary>Reads the row; values a newer version of the app stored fall back to their default.</summary>
    private static ReaderSettings Map(SqliteDataReader reader)
    {
        var defaults = ReaderSettings.Default;

        return new ReaderSettings(
            ReaderSettings.ClampFontSize(reader.GetInt32(0)),
            Known(reader.GetInt32(1), defaults.Font),
            Known(reader.GetInt32(2), defaults.LineSpacing),
            Known(reader.GetInt32(3), defaults.Margins),
            Known(reader.GetInt32(4), defaults.Theme));
    }

    private static TEnum Known<TEnum>(int stored, TEnum fallback)
        where TEnum : struct, Enum
    {
        var value = (TEnum)Enum.ToObject(typeof(TEnum), stored);

        return Enum.IsDefined(value) ? value : fallback;
    }
}
