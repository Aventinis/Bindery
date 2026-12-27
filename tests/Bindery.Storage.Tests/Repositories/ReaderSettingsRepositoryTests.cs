using Bindery.Core.Reading;
using Bindery.Storage.Tests.Infrastructure;
using Microsoft.Data.Sqlite;

namespace Bindery.Storage.Tests.Repositories;

public sealed class ReaderSettingsRepositoryTests : IDisposable
{
    private readonly TestStorage _storage = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _storage.Dispose();

    [Fact]
    public async Task GetAsync_ReturnsTheDefaultsBeforeAnythingWasStored()
    {
        Assert.Equal(ReaderSettings.Default, await _storage.ReaderSettings.GetAsync(Ct));
    }

    [Fact]
    public async Task SetAsync_StoresTheSettings()
    {
        var settings = new ReaderSettings(24, ReaderFont.Sans, ReaderLineSpacing.Relaxed, ReaderMargins.Wide, ReaderTheme.Night);

        await _storage.ReaderSettings.SetAsync(settings, Ct);

        Assert.Equal(settings, await _storage.ReaderSettings.GetAsync(Ct));
    }

    [Fact]
    public async Task SetAsync_ReplacesThePreviousSettings()
    {
        await _storage.ReaderSettings.SetAsync(ReaderSettings.Default with { Theme = ReaderTheme.Night }, Ct);
        var later = ReaderSettings.Default with { Theme = ReaderTheme.Sepia, FontSize = 16 };

        await _storage.ReaderSettings.SetAsync(later, Ct);

        Assert.Equal(later, await _storage.ReaderSettings.GetAsync(Ct));
    }

    [Theory]
    [InlineData(ReaderSettings.MinFontSize - 1)]
    [InlineData(ReaderSettings.MaxFontSize + 1)]
    public async Task SetAsync_RejectsAFontSizeOutOfRange(int fontSize)
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => _storage.ReaderSettings.SetAsync(ReaderSettings.Default with { FontSize = fontSize }, Ct));
    }

    [Fact]
    public async Task SetAsync_RejectsAnUnknownValue()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => _storage.ReaderSettings.SetAsync(ReaderSettings.Default with { Theme = (ReaderTheme)9 }, Ct));
    }

    [Fact]
    public async Task GetAsync_FallsBackForValuesThisVersionDoesNotKnow()
    {
        await _storage.ReaderSettings.SetAsync(ReaderSettings.Default with { Font = ReaderFont.Sans }, Ct);
        await ExecuteAsync("UPDATE reader_settings SET theme = 9, margins = -1, font_size = 99;");

        var settings = await _storage.ReaderSettings.GetAsync(Ct);

        Assert.Equal(ReaderSettings.Default with { Font = ReaderFont.Sans, FontSize = ReaderSettings.MaxFontSize }, settings);
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new SqliteConnection($"Data Source={Path.Combine(_storage.RootDirectory, "bindery.db")}");
        await connection.OpenAsync(Ct);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(Ct);
    }
}
