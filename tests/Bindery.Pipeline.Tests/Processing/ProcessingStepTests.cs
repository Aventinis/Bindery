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
    public async Task DeriveTextStep_DerivesTextAndRoleFromTheLayout()
    {
        var derivation = new FakePageDerivation { Role = PageRole.Contents };
        var context = CreateContext();
        context.Recognition = FakeProcessingStep.Result("Recognized");

        await new DeriveTextStep(derivation).ExecuteAsync(context, Token);

        Assert.Same(context.Recognition, Assert.Single(derivation.Calls));
        Assert.Equal("Arranged: Recognized", context.Derived?.Text);
        Assert.Equal(PageRole.Contents, context.Derived?.SuggestedRole);
    }

    [Fact]
    public async Task DeriveTextStep_RecordsTheVersionOfTheRules()
    {
        var context = CreateContext();
        context.Recognition = FakeProcessingStep.Result("Recognized");

        await new DeriveTextStep(new FakePageDerivation { Version = 7 }).ExecuteAsync(context, Token);

        Assert.Equal(7, context.DerivationVersion);
    }

    [Fact]
    public async Task DeriveTextStep_NeedsARecognition()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => new DeriveTextStep(new FakePageDerivation()).ExecuteAsync(CreateContext(), Token));
    }

    private PageProcessingContext CreateContext()
    {
        Directory.CreateDirectory(_files.Root);

        return new PageProcessingContext(_page, Path.Combine(_files.Root, "page.jpg"));
    }
}
