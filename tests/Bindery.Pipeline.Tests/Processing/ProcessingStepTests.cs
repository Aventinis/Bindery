using Bindery.Core.Models;
using Bindery.Core.Ocr;
using Bindery.Core.Processing;
using Bindery.Pipeline.Processing;
using Bindery.Pipeline.Tests.Infrastructure;

namespace Bindery.Pipeline.Tests.Processing;

public sealed class ProcessingStepTests : IDisposable
{
    private readonly DirectoryBookFileStore _files = new();
    private readonly Page _page = new(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), PageSide.Left, PageProcessingState.Processing, null);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _files.Dispose();
    }

    [Fact]
    public async Task PrepareImageStep_WritesThePreparedPageToTheWorkFile()
    {
        var images = new FakePageImageService();
        var context = CreateContext();

        await new PrepareImageStep(images).ExecuteAsync(context, Token);

        Assert.Equal([_page.Id], images.Pages);
        Assert.Equal(context.WorkFilePath, context.ImagePath);
        Assert.Equal(FakePageImageService.Image, await File.ReadAllBytesAsync(context.WorkFilePath, Token));
    }

    [Fact]
    public async Task RecognizeTextStep_RecognizesThePreparedImage()
    {
        var engine = new FakeOcrEngine();
        var context = CreateContext();
        context.ImagePath = "/prepared/page.jpg";

        await new RecognizeTextStep(engine).ExecuteAsync(context, Token);

        var call = Assert.Single(engine.Calls);
        Assert.Equal("/prepared/page.jpg", call.ImagePath);
        Assert.Same(OcrOptions.Default, call.Options);
        Assert.Equal("Recognized", context.Recognition?.Text);
    }

    [Fact]
    public async Task RecognizeTextStep_NeedsAPreparedImage()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => new RecognizeTextStep(new FakeOcrEngine()).ExecuteAsync(CreateContext(), Token));
    }

    [Fact]
    public async Task ArrangeTextStep_PutsTheRecognizedTextIntoReadingOrder()
    {
        var readingOrder = new FakeReadingOrder();
        var context = CreateContext();
        context.Recognition = FakeProcessingStep.Result("Recognized");

        await new ArrangeTextStep(readingOrder).ExecuteAsync(context, Token);

        Assert.Same(context.Recognition, Assert.Single(readingOrder.Calls));
        Assert.Equal("Arranged: Recognized", context.Text);
    }

    [Fact]
    public async Task ArrangeTextStep_NeedsARecognition()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => new ArrangeTextStep(new FakeReadingOrder()).ExecuteAsync(CreateContext(), Token));
    }

    [Fact]
    public async Task ClassifyPageStep_SuggestsTheRoleFromTheLayout()
    {
        var classifier = new FakePageRoleClassifier { Role = PageRole.Contents };
        var context = CreateContext();
        context.Recognition = FakeProcessingStep.Result("Recognized");

        await new ClassifyPageStep(classifier).ExecuteAsync(context, Token);

        Assert.Same(context.Recognition, Assert.Single(classifier.Calls));
        Assert.Equal(PageRole.Contents, context.SuggestedRole);
    }

    [Fact]
    public async Task ClassifyPageStep_NeedsARecognition()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => new ClassifyPageStep(new FakePageRoleClassifier()).ExecuteAsync(CreateContext(), Token));
    }

    private PageProcessingContext CreateContext()
    {
        Directory.CreateDirectory(_files.Root);

        return new PageProcessingContext(_page, Path.Combine(_files.Root, "page.jpg"));
    }
}
