using Bindery.Core.Export;
using Bindery.Core.Imaging;
using Bindery.Core.Library;
using Bindery.Core.Ocr;
using Bindery.Core.Preparation;
using Bindery.Core.Processing;
using Bindery.Core.Reading;
using Bindery.Core.Scanning;
using Bindery.Core.Splitting;
using Bindery.Core.Storage;
using Bindery.Core.Text;
using Bindery.Pipeline.Processing;
using Bindery.Pipeline.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Bindery.Pipeline.Tests.DependencyInjection;

public sealed class BinderyPipelineServiceCollectionExtensionsTests
{
    [Fact]
    public void AddBinderyPipeline_ReturnsSameCollectionForChaining()
    {
        var services = new ServiceCollection();

        var result = services.AddBinderyPipeline();

        Assert.Same(services, result);
    }

    [Fact]
    public void AddBinderyPipeline_ProducesValidServiceProviderWithItsDependencies()
    {
        var services = AddDependencies(new ServiceCollection()).AddBinderyPipeline();
        var options = new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true };

        using var provider = services.BuildServiceProvider(options);

        Assert.NotNull(provider.GetService<ICaptureService>());
        Assert.NotNull(provider.GetService<ICaptureSharpnessCheck>());
        Assert.NotNull(provider.GetService<IScanSessionRecovery>());
        Assert.NotNull(provider.GetService<IPageSplitService>());
        Assert.NotNull(provider.GetService<IPageImageService>());
        Assert.NotNull(provider.GetService<IPageProcessingWorker>());
        Assert.NotNull(provider.GetService<IBackgroundProcessing>());
        Assert.NotNull(provider.GetService<IOutdatedPageDeriver>());
        Assert.NotNull(provider.GetService<IOutdatedPictureFinder>());
        Assert.NotNull(provider.GetService<IBookProcessingService>());
        Assert.NotNull(provider.GetService<IBookTextService>());
        Assert.NotNull(provider.GetService<IWordSuggestionService>());
        Assert.NotNull(provider.GetService<IBookOutlineService>());
        Assert.NotNull(provider.GetService<IBookContentService>());
        Assert.NotNull(provider.GetService<IPageReviewService>());
        Assert.NotNull(provider.GetService<IBookExportService>());
        Assert.NotNull(provider.GetService<IBookCoverThumbnails>());
        Assert.NotNull(provider.GetService<ILibraryService>());
        Assert.NotNull(provider.GetService<IReaderService>());
        Assert.Equal(["prepare", "recognize", "derive", "pictures"], provider.GetServices<IPageProcessingStep>().Select(step => step.Name));
    }

    [Fact]
    public void AddBinderyPipeline_RegistersTheContentRulesOnceEvenWhenCalledTwice()
    {
        using var provider = AddDependencies(new ServiceCollection()).AddBinderyPipeline().AddBinderyPipeline().BuildServiceProvider();

        var rules = Assert.Single(provider.GetServices<IEbookRulesVersion>());
        Assert.Equal("content", rules.Name);
        Assert.True(rules.Version >= 1);
    }

    [Fact]
    public void AddBinderyPipeline_ThrowsForNullCollection()
    {
        IServiceCollection services = null!;

        Assert.Throws<ArgumentNullException>(() => services.AddBinderyPipeline());
    }

    private static IServiceCollection AddDependencies(IServiceCollection services)
    {
        var files = new DirectoryBookFileStore();

        services.AddSingleton<IScanCamera, FakeScanCamera>();
        services.AddSingleton<IScanSessionStore, InMemoryScanSessionStore>();
        services.AddSingleton<IBookFileStore>(files);
        services.AddSingleton<ICaptureRepository>(new InMemoryCaptureRepository(files));
        services.AddSingleton<ICaptureSplitRepository, InMemoryCaptureSplitRepository>();
        services.AddSingleton<IPageRepository, InMemoryPageRepository>();
        services.AddSingleton<IThumbnailRenderer, FakeThumbnailRenderer>();
        services.AddSingleton<IGutterDetector, FakeGutterDetector>();
        services.AddSingleton<ISharpnessMeter, FakeSharpnessMeter>();
        services.AddSingleton<IPagePreparer, FakePagePreparer>();
        services.AddSingleton<ISpreadPictureRenderer, FakeSpreadPictureRenderer>();
        services.AddSingleton<IOcrEngine, FakeOcrEngine>();
        services.AddSingleton<IPageDerivation, FakePageDerivation>();
        services.AddSingleton<IPageDerivationRepository, InMemoryPageDerivationRepository>();
        services.AddSingleton<IPageTextRepository, InMemoryPageTextRepository>();
        services.AddSingleton<IPageLayoutRepository, InMemoryPageLayoutRepository>();
        services.AddSingleton<IPagePictureRepository, InMemoryPagePictureRepository>();
        services.AddSingleton<IPictureRegionFinder, FakePictureRegionFinder>();
        services.AddSingleton<IPageLineExtractor, RecordingPageLineExtractor>();
        services.AddSingleton<IEditableTextFormatter, RecordingEditableTextFormatter>();
        services.AddSingleton<IBookTextComposer, RecordingBookTextComposer>();
        services.AddSingleton<IPageWordExtractor, RecordingPageWordExtractor>();
        services.AddSingleton<IWordSuggester, RecordingWordSuggester>();
        services.AddSingleton<IWordDismissalRepository, InMemoryWordDismissalRepository>();
        services.AddSingleton<IBookRepository, InMemoryBookRepository>();
        services.AddSingleton<IBookVersionRepository, InMemoryBookVersionRepository>();
        services.AddSingleton<IChapterRepository, InMemoryChapterRepository>();
        services.AddSingleton<IChapterSuggester>(new FixedChapterSuggester());
        services.AddSingleton<IChapterDivider, RecordingChapterDivider>();
        services.AddSingleton<ITypesetter, RecordingTypesetter>();
        services.AddSingleton<IContentsReader, FixedContentsReader>();
        services.AddSingleton<IContentsChapterMatcher, RecordingContentsChapterMatcher>();
        services.AddSingleton<IEpubWriter, RecordingEpubWriter>();
        services.AddSingleton<IEpubReader>(new FixedEpubReader(new EpubOutline("Book", "de", [], [])));
        services.AddSingleton<IReadingPositionRepository, InMemoryReadingPositionRepository>();
        services.AddSingleton<IPageProcessingRepository>(provider => new InMemoryPageProcessingRepository(
            (InMemoryPageRepository)provider.GetRequiredService<IPageRepository>(),
            (InMemoryCaptureRepository)provider.GetRequiredService<ICaptureRepository>()));
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));

        return services;
    }
}
