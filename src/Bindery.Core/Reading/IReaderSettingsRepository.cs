namespace Bindery.Core.Reading;

/// <summary>
/// Stores the reader settings, one set for all books.
/// </summary>
public interface IReaderSettingsRepository
{
    /// <summary>
    /// Returns the stored settings, or <see cref="ReaderSettings.Default"/> if none were stored. Values this version
    /// does not know fall back to their default; the font size is kept within its range.
    /// </summary>
    Task<ReaderSettings> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>Stores the settings, replacing the previous ones.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The font size lies outside its range or a value is not defined.</exception>
    Task SetAsync(ReaderSettings settings, CancellationToken cancellationToken = default);
}
