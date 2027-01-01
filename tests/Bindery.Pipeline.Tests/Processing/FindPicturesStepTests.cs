using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Core.Processing;
using Bindery.Pipeline.Processing;
using Bindery.Pipeline.Tests.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;

namespace Bindery.Pipeline.Tests.Processing;

public sealed class FindPicturesStepTests
{
    private const string Image = "prepared.jpg";

    private readonly Page _page = new(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), PageSide.Left, PageProcessingState.Processing, null);
    private readonly FakePictureRegionFinder _finder = new() { Version = 4 };

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ExecuteAsync_SearchesThePreparedImageAndRecordsTheVersion()
    {
        PictureRegion[] regions = [new(0.1, 0.5, 0.8, 0.4)];
        _finder.Regions = regions;
        var context = CreateContext();

        await Step().ExecuteAsync(context, Token);

        Assert.Equal(Image, Assert.Single(_finder.Images));
        Assert.Equal(regions, context.Pictures);
        Assert.Equal(4, context.PictureVersion);
    }

    [Fact]
    public async Task ExecuteAsync_LeavesThePageUnsearchedWhenTheSearchFails()
    {
        _finder.Failure = new InvalidDataException("Broken image.");
        var context = CreateContext();

        await Step().ExecuteAsync(context, Token);

        Assert.Null(context.Pictures);
        Assert.Equal(0, context.PictureVersion);
    }

    [Fact]
    public async Task ExecuteAsync_LetsCancellationThrough()
    {
        _finder.Failure = new OperationCanceledException();

        await Assert.ThrowsAsync<OperationCanceledException>(() => Step().ExecuteAsync(CreateContext(), Token));
    }

    [Fact]
    public async Task ExecuteAsync_NeedsAPreparedImageAndARecognition()
    {
        var withoutImage = new PageProcessingContext(_page, Image) { Recognition = FakeProcessingStep.Result("Text") };
        var withoutRecognition = new PageProcessingContext(_page, Image) { ImagePath = Image };

        await Assert.ThrowsAsync<InvalidOperationException>(() => Step().ExecuteAsync(withoutImage, Token));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Step().ExecuteAsync(withoutRecognition, Token));
    }

    private PageProcessingContext CreateContext()
    {
        return new PageProcessingContext(_page, Image)
        {
            ImagePath = Image,
            Recognition = FakeProcessingStep.Result("Text"),
        };
    }

    private FindPicturesStep Step()
    {
        return new FindPicturesStep(_finder, NullLogger<FindPicturesStep>.Instance);
    }
}
