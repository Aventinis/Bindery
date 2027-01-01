using Bindery.Core.Imaging;
using Bindery.Core.Storage;
using Bindery.Pipeline.Processing;
using Bindery.Pipeline.Tests.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;

namespace Bindery.Pipeline.Tests.Processing;

public sealed class OutdatedPictureFinderTests : IDisposable
{
    private readonly Guid _bookId = Guid.CreateVersion7();
    private readonly DirectoryBookFileStore _files = new();
    private readonly InMemoryPagePictureRepository _repository = new();
    private readonly InMemoryPageLayoutRepository _layouts = new();
    private readonly FakePageImageService _images = new();
    private readonly FakePictureRegionFinder _finder = new() { Version = 2 };
    private readonly ProcessingSignal _signal = new();
    private readonly PageProcessingOptions _options;

    public OutdatedPictureFinderTests()
    {
        Directory.CreateDirectory(_files.Root);
        _options = new PageProcessingOptions(_files.Root);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _files.Dispose();
    }

    [Fact]
    public async Task FindBatchAsync_ReportsNothingToDoWithoutOutdatedPages()
    {
        Assert.False(await Finder().FindBatchAsync(Token));
        Assert.Empty(_images.Pages);
    }

    [Fact]
    public async Task FindBatchAsync_SearchesThePageImagePreparedAgain()
    {
        PictureRegion[] regions = [new(0.1, 0.1, 0.8, 0.3)];
        _finder.Regions = regions;
        var pageId = AddOutdatedPage();

        var found = await Finder().FindBatchAsync(Token);

        Assert.True(found);
        Assert.Equal(pageId, Assert.Single(_images.Pages));
        Assert.Equal(_options.WorkFilePath, Assert.Single(_finder.Images));
        var (stored, version) = _repository.Replacements[pageId];
        Assert.Equal(regions, stored);
        Assert.Equal(2, version);
    }

    [Fact]
    public async Task FindBatchAsync_DeletesTheWorkFileAfterwards()
    {
        AddOutdatedPage();

        await Finder().FindBatchAsync(Token);

        Assert.False(File.Exists(_options.WorkFilePath));
    }

    [Fact]
    public async Task FindBatchAsync_TakesAtMostOneBatch()
    {
        for (var index = 0; index < OutdatedPictureFinder.BatchSize + 2; index++)
        {
            AddOutdatedPage();
        }

        await Finder().FindBatchAsync(Token);

        Assert.Equal(OutdatedPictureFinder.BatchSize, _repository.Replacements.Count);
        Assert.Equal(2, _repository.Outdated.Count);
    }

    [Fact]
    public async Task FindBatchAsync_MarksAPageWithoutLayout()
    {
        var pageId = Guid.CreateVersion7();
        _repository.Outdated.Add(new OutdatedPage(pageId, _bookId));

        await Finder().FindBatchAsync(Token);

        Assert.Equal(2, _repository.Marks[pageId]);
        Assert.Empty(_images.Pages);
    }

    [Fact]
    public async Task FindBatchAsync_MarksAPageWhosePhotoCannotBePrepared()
    {
        var pageId = AddOutdatedPage();
        _images.Fails = true;

        await Finder().FindBatchAsync(Token);

        Assert.Equal(2, _repository.Marks[pageId]);
        Assert.Empty(_repository.Replacements);
        Assert.False(File.Exists(_options.WorkFilePath));
    }

    [Fact]
    public async Task FindBatchAsync_MarksAPageThatCannotBeSearched()
    {
        var pageId = AddOutdatedPage();
        _finder.Failure = new InvalidDataException("Broken image.");

        await Finder().FindBatchAsync(Token);

        Assert.Equal(2, _repository.Marks[pageId]);
    }

    [Fact]
    public async Task FindBatchAsync_ReportsProgressOncePerBook()
    {
        var otherBook = Guid.CreateVersion7();
        AddOutdatedPage();
        AddOutdatedPage(otherBook);
        var reported = new List<Guid>();
        _signal.ProgressChanged += (_, bookId) => reported.Add(bookId);

        await Finder().FindBatchAsync(Token);

        Assert.Equal([_bookId, otherBook], reported);
    }

    private Guid AddOutdatedPage(Guid? bookId = null)
    {
        var pageId = Guid.CreateVersion7();
        _layouts.Layouts[pageId] = FakeProcessingStep.Result("Text");
        _repository.Outdated.Add(new OutdatedPage(pageId, bookId ?? _bookId));

        return pageId;
    }

    private OutdatedPictureFinder Finder()
    {
        return new OutdatedPictureFinder(
            _repository,
            _layouts,
            _images,
            _finder,
            _signal,
            _options,
            NullLogger<OutdatedPictureFinder>.Instance);
    }
}
