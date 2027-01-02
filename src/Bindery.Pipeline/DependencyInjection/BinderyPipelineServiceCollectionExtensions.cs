using Bindery.Core.Export;
using Bindery.Core.Library;
using Bindery.Core.Preparation;
using Bindery.Core.Processing;
using Bindery.Core.Reading;
using Bindery.Core.Scanning;
using Bindery.Core.Splitting;
using Bindery.Core.Text;
using Bindery.Pipeline.Capturing;
using Bindery.Pipeline.Export;
using Bindery.Pipeline.Library;
using Bindery.Pipeline.Pictures;
using Bindery.Pipeline.Preparation;
using Bindery.Pipeline.Processing;
using Bindery.Pipeline.Reading;
using Bindery.Pipeline.Review;
using Bindery.Pipeline.Splitting;
using Bindery.Pipeline.Text;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers the services of the <c>Bindery.Pipeline</c> library.
/// </summary>
public static class BinderyPipelineServiceCollectionExtensions
{
    /// <summary>
    /// Adds all services of <c>Bindery.Pipeline</c> to the service collection. They rely on the storage
    /// (<c>AddBinderyStorage</c>), imaging (<c>AddBinderyImaging</c>), text (<c>AddBinderyText</c>), EPUB
    /// (<c>AddBinderyEpub</c>), a platform <c>IScanCamera</c>, <c>IScanSessionStore</c> and <c>IOcrEngine</c>.
    /// </summary>
    /// <param name="services">The service collection to add the services to.</param>
    /// <param name="workDirectory">
    /// Where the processing worker writes the prepared image of the page in progress (e.g. the app's cache
    /// directory); a folder in the temporary directory if omitted.
    /// </param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddBinderyPipeline(this IServiceCollection services, string? workDirectory = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        var directory = workDirectory ?? Path.Combine(Path.GetTempPath(), "bindery-processing");

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(new PageProcessingOptions(directory));
        services.AddSingleton<ProcessingSignal>();
        services.AddSingleton<IPageSplitService, PageSplitService>();
        services.AddSingleton<IPageDecisionTransfer, PageDecisionTransfer>();
        services.AddSingleton<ICaptureService, CaptureService>();
        services.AddSingleton<ICaptureSharpnessCheck, CaptureSharpnessCheck>();
        services.AddSingleton<IScanSessionRecovery, ScanSessionRecovery>();
        services.AddSingleton<IPageImageService, PageImageService>();

        // Steps run in this order.
        services.AddSingleton<IPageProcessingStep, PrepareImageStep>();
        services.AddSingleton<IPageProcessingStep, RecognizeTextStep>();
        services.AddSingleton<IPageProcessingStep, DeriveTextStep>();
        services.AddSingleton<IPageProcessingStep, FindPicturesStep>();
        services.AddSingleton<IOutdatedPageDeriver, OutdatedPageDeriver>();
        services.AddSingleton<IOutdatedPictureFinder, OutdatedPictureFinder>();
        services.AddSingleton<IPageProcessingWorker, PageProcessingWorker>();
        services.AddSingleton<IBackgroundProcessing, BackgroundProcessing>();
        services.AddSingleton<IBookProcessingService, BookProcessingService>();
        services.AddSingleton<IBookTextService, BookTextService>();
        services.AddSingleton<IWordSuggestionService, WordSuggestionService>();
        services.AddSingleton<IBookOutlineService, BookOutlineService>();
        services.AddSingleton<IPictureSpreadFinder, PictureSpreadFinder>();
        services.AddSingleton<IBookContentService, BookContentService>();
        services.AddSingleton<IPageReviewService, PageReviewService>();
        services.AddSingleton<IBookExportService, BookExportService>();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IEbookRulesVersion, BookContentRules>());
        services.AddSingleton<IBookCoverThumbnails, BookCoverThumbnails>();
        services.AddSingleton<ILibraryService, LibraryService>();
        services.AddSingleton<IReaderService, ReaderService>();

        return services;
    }
}
