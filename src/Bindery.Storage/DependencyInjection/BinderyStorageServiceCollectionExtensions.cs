using Bindery.Core.Reading;
using Bindery.Core.Storage;
using Bindery.Storage;
using Bindery.Storage.Database;
using Bindery.Storage.Database.Migrations;
using Bindery.Storage.Files;
using Bindery.Storage.Maintenance;
using Bindery.Storage.Repositories;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers the services of the <c>Bindery.Storage</c> library.
/// </summary>
public static class BinderyStorageServiceCollectionExtensions
{
    /// <summary>
    /// Adds the SQLite database, the per-book file store and all repositories.
    /// </summary>
    /// <param name="services">The service collection to add the services to.</param>
    /// <param name="rootDirectory">
    /// Directory for the database and the book files, e.g. <c>FileSystem.AppDataDirectory</c>.
    /// </param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddBinderyStorage(this IServiceCollection services, string rootDirectory)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(new StorageOptions(rootDirectory));
        services.AddSingleton(_ => new SchemaMigrator(MigrationCatalog.All));
        services.AddSingleton<SqliteConnectionFactory>();

        services.AddSingleton<IBookFileStore, BookFileStore>();
        services.AddSingleton<IBookRepository, BookRepository>();
        services.AddSingleton<IBookVersionRepository, BookVersionRepository>();
        services.AddSingleton<ICaptureRepository, CaptureRepository>();
        services.AddSingleton<ICaptureSplitRepository, CaptureSplitRepository>();
        services.AddSingleton<IPageRepository, PageRepository>();
        services.AddSingleton<IPageTextRepository, PageTextRepository>();
        services.AddSingleton<IPageLayoutRepository, PageLayoutRepository>();
        services.AddSingleton<IPageProcessingRepository, PageProcessingRepository>();
        services.AddSingleton<IPageDerivationRepository, PageDerivationRepository>();
        services.AddSingleton<IPagePictureRepository, PagePictureRepository>();
        services.AddSingleton<IWordDismissalRepository, WordDismissalRepository>();
        services.AddSingleton<IChapterRepository, ChapterRepository>();
        services.AddSingleton<IReadingPositionRepository, ReadingPositionRepository>();
        services.AddSingleton<IReaderSettingsRepository, ReaderSettingsRepository>();
        services.AddSingleton<IStorageMaintenance, StorageMaintenance>();

        return services;
    }
}
