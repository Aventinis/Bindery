using Bindery.Core.Reading;
using Bindery.Core.Storage;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace Bindery.Storage.Tests.Infrastructure;

/// <summary>
/// A complete storage setup (real SQLite database and file store) in a fresh temporary directory.
/// </summary>
internal sealed class TestStorage : IDisposable
{
    private readonly ServiceProvider _provider;

    public TestStorage()
    {
        RootDirectory = Path.Combine(Path.GetTempPath(), "bindery-tests", Guid.NewGuid().ToString("N"));
        Clock = new ManualTimeProvider(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));

        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(Clock);
        services.AddBinderyStorage(RootDirectory);

        _provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    public string RootDirectory { get; }

    public ManualTimeProvider Clock { get; }

    public IBookRepository Books => Get<IBookRepository>();

    public IBookVersionRepository Versions => Get<IBookVersionRepository>();

    public ICaptureRepository Captures => Get<ICaptureRepository>();

    public ICaptureSplitRepository Splits => Get<ICaptureSplitRepository>();

    public IPageRepository Pages => Get<IPageRepository>();

    public IPageTextRepository Texts => Get<IPageTextRepository>();

    public IPageLayoutRepository Layouts => Get<IPageLayoutRepository>();

    public IPageProcessingRepository Processing => Get<IPageProcessingRepository>();

    public IPageDerivationRepository Derivations => Get<IPageDerivationRepository>();

    public IPagePictureRepository Pictures => Get<IPagePictureRepository>();

    public IChapterRepository Chapters => Get<IChapterRepository>();

    public IWordDismissalRepository WordDismissals => Get<IWordDismissalRepository>();

    public IReadingPositionRepository ReadingPositions => Get<IReadingPositionRepository>();

    public IReaderSettingsRepository ReaderSettings => Get<IReaderSettingsRepository>();

    public IBookFileStore Files => Get<IBookFileStore>();

    public T Get<T>()
        where T : notnull
    {
        return _provider.GetRequiredService<T>();
    }

    public void Dispose()
    {
        _provider.Dispose();
        SqliteConnection.ClearAllPools();

        if (Directory.Exists(RootDirectory))
        {
            Directory.Delete(RootDirectory, recursive: true);
        }
    }
}
