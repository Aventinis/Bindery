using Bindery.Core.Ocr;
using Bindery.Storage.Layouts;
using Bindery.Storage.Tests.Infrastructure;

namespace Bindery.Storage.Tests.Repositories;

public sealed class PageLayoutRepositoryTests : IDisposable
{
    private readonly TestStorage _storage = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _storage.Dispose();

    [Fact]
    public async Task GetAsync_ReturnsNullForAPageWithoutLayout()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);

        Assert.Null(await _storage.Layouts.GetAsync(left.Id, Ct));
    }

    [Fact]
    public async Task GetAsync_ReturnsTheStoredLayoutWithPositionsAndConfidences()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        var word = new OcrWord("Wörter", new OcrBoundingBox(12, 34, 56, 18), null);
        var line = new OcrLine("Zwei Wörter", new OcrBoundingBox(5, 30, 120, 22), 0.75, [word]);
        var layout = new OcrResult(1200, 1900, [new OcrBlock(new OcrBoundingBox(5, 30, 120, 22), [line])]);
        await CompleteAsync(left.Id, layout);

        var stored = await _storage.Layouts.GetAsync(left.Id, Ct);

        Assert.NotNull(stored);
        Assert.Equal((1200, 1900), (stored.ImageWidth, stored.ImageHeight));
        var storedLine = Assert.Single(Assert.Single(stored.Blocks).Lines);
        Assert.Equal(("Zwei Wörter", new OcrBoundingBox(5, 30, 120, 22), 0.75), (storedLine.Text, storedLine.Bounds, storedLine.Confidence));
        Assert.Equal(word, Assert.Single(storedLine.Words));
    }

    [Fact]
    public async Task GetAsync_KeepsAnEmptyPage()
    {
        var (_, _, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await CompleteAsync(left.Id, OcrResult.Empty(800, 1200));

        var stored = await _storage.Layouts.GetAsync(left.Id, Ct);

        Assert.NotNull(stored);
        Assert.Empty(stored.Blocks);
    }

    [Fact]
    public async Task DeletingTheCapture_DeletesTheLayout()
    {
        var (_, capture, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await CompleteAsync(left.Id, TestData.Layout("Line"));

        await _storage.Captures.DeleteAsync(capture.Id, Ct);

        Assert.Null(await _storage.Layouts.GetAsync(left.Id, Ct));
    }

    [Fact]
    public void Deserialize_RejectsAnUnknownVersion()
    {
        Assert.Throws<InvalidDataException>(() => LayoutSerializer.Deserialize("""{"v":99,"b":[]}""", 10, 10));
    }

    [Fact]
    public void Deserialize_RejectsInvalidJson()
    {
        Assert.Throws<InvalidDataException>(() => LayoutSerializer.Deserialize("not json", 10, 10));
    }

    [Fact]
    public void Serialize_WritesCompactJson()
    {
        var json = LayoutSerializer.Serialize(TestData.Layout("Line"));

        Assert.Equal("""{"v":1,"b":[{"r":[10,20,400,30],"l":[{"t":"Line","r":[10,20,400,24],"c":0.9,"w":[{"t":"Line","r":[10,20,400,24],"c":0.9}]}]}]}""", json);
    }

    private async Task CompleteAsync(Guid pageId, OcrResult layout)
    {
        await _storage.Processing.ClaimNextAsync(null, Ct);
        Assert.True(await _storage.Processing.CompleteAsync(pageId, TestData.Recognition(layout.Text, null, layout), Ct));
    }
}
