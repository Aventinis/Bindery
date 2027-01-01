using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Core.Ocr;
using Bindery.Core.Storage;
using Bindery.Core.Text;
using Bindery.Pipeline.Review;
using Bindery.Pipeline.Tests.Infrastructure;

namespace Bindery.Pipeline.Tests.Review;

public sealed class PageReviewServiceTests
{
    private readonly Page _page = new(
        Guid.CreateVersion7(),
        Guid.CreateVersion7(),
        Guid.CreateVersion7(),
        PageSide.Left,
        PageProcessingState.Completed,
        null);

    private readonly InMemoryPageTextRepository _texts = new();
    private readonly InMemoryPageLayoutRepository _layouts = new();
    private readonly FakePageDerivation _derivation = new();
    private readonly InMemoryPagePictureRepository _pictures = new();
    private readonly RecordingPageLineExtractor _extractor = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task LoadAsync_FormatsTheLayoutOfARecognizedPage()
    {
        Recognized("recognized", 0.65);

        var review = await Service().LoadAsync(_page.Id, Ct);

        Assert.Equal(_page, review.Page);
        Assert.Equal("formatted: layout", review.Text);
        Assert.Equal(PageTextSource.Ocr, review.Source);
        Assert.Equal(0.65, review.Confidence);
        Assert.True(review.CanRevert);
        Assert.True(review.IsUncertain);
        Assert.False(review.IsEdited);
    }

    [Fact]
    public async Task LoadAsync_LeavesOutTheLabelsWithinThePagesPictures()
    {
        Recognized("recognized", 0.65);
        var picture = new PagePicture(Guid.CreateVersion7(), _page.Id, new(0.1, 0.5, 0.8, 0.3), PictureSource.Suggested);
        _pictures.Pictures.Add(picture);

        await Service().LoadAsync(_page.Id, Ct);

        Assert.Equal(picture, Assert.Single(_extractor.Pictures[_page.Id]));
    }

    [Fact]
    public async Task LoadAsync_ReturnsTheWordsOfTheLayoutWithTheirPlace()
    {
        Recognized("„recognized,", 0.65);

        var review = await Service().LoadAsync(_page.Id, Ct);

        Assert.NotNull(review.Words);
        Assert.Equal(new PixelSize(800, 1200), review.Words.ImageSize);
        Assert.Equal(new ReviewWord("recognized", 0.8, new OcrBoundingBox(10, 10, 200, 20)), Assert.Single(review.Words.Words));
    }

    [Fact]
    public async Task LoadAsync_ReturnsNoWordsForTextTheUserEdited()
    {
        Recognized("recognized", 0.65);
        await _texts.SaveAsync(_page.Id, "edited", PageTextSource.UserEdited, 0.65, Ct);

        var review = await Service().LoadAsync(_page.Id, Ct);

        Assert.Null(review.Words);
    }

    [Fact]
    public async Task LoadAsync_ReturnsNoWordsWithoutLayout()
    {
        await _texts.SaveAsync(_page.Id, "recognized before layouts", PageTextSource.Ocr, 0.9, Ct);

        var review = await Service().LoadAsync(_page.Id, Ct);

        Assert.Null(review.Words);
    }

    [Fact]
    public async Task LoadAsync_ReturnsTheTextTheUserEdited()
    {
        Recognized("recognized", 0.65);
        await _texts.SaveAsync(_page.Id, "# Chapter\n\nedited", PageTextSource.UserEdited, 0.65, Ct);

        var review = await Service().LoadAsync(_page.Id, Ct);

        Assert.Equal("# Chapter\n\nedited", review.Text);
        Assert.True(review.IsEdited);
        Assert.False(review.IsUncertain);
    }

    [Fact]
    public async Task LoadAsync_ReturnsTheTextOfAPageWithoutLayout()
    {
        await _texts.SaveAsync(_page.Id, "recognized before layouts", PageTextSource.Ocr, 0.9, Ct);

        var review = await Service().LoadAsync(_page.Id, Ct);

        Assert.Equal("recognized before layouts", review.Text);
        Assert.False(review.CanRevert);
    }

    [Fact]
    public async Task LoadAsync_ReturnsAnEmptyTextForAPageNotRecognizedYet()
    {
        var review = await Service().LoadAsync(_page.Id, Ct);

        Assert.Equal(string.Empty, review.Text);
        Assert.Null(review.Source);
        Assert.False(review.IsUncertain);
    }

    [Fact]
    public async Task LoadAsync_ThrowsForAnUnknownPage()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Service().LoadAsync(Guid.CreateVersion7(), Ct));
    }

    [Fact]
    public async Task SaveAsync_StoresTheUsersTextAndKeepsTheConfidence()
    {
        Recognized("recognized", 0.65);

        var saved = await Service().SaveAsync(_page.Id, "corrected  \r\nline\r\n\r\n", Ct);

        Assert.True(saved);
        var text = _texts.Texts[_page.Id];
        Assert.Equal("corrected\nline", text.Text);
        Assert.Equal(PageTextSource.UserEdited, text.Source);
        Assert.Equal(0.65, text.Confidence);
    }

    [Fact]
    public async Task SaveAsync_DoesNotSaveAnUnchangedText()
    {
        Recognized("recognized", 0.65);

        var saved = await Service().SaveAsync(_page.Id, "formatted: layout \n", Ct);

        Assert.False(saved);
        Assert.Equal(PageTextSource.Ocr, _texts.Texts[_page.Id].Source);
    }

    [Fact]
    public async Task SaveAsync_StoresTextForAPageWithoutText()
    {
        var saved = await Service().SaveAsync(_page.Id, "typed by hand", Ct);

        Assert.True(saved);
        Assert.Equal(new PageText(_page.Id, "typed by hand", PageTextSource.UserEdited, null, DateTimeOffset.UnixEpoch), _texts.Texts[_page.Id]);
    }

    [Fact]
    public async Task RevertAsync_RestoresTheRecognizedTextFromTheLayout()
    {
        Recognized("recognized", 0.65);
        await _texts.SaveAsync(_page.Id, "edited", PageTextSource.UserEdited, 0.65, Ct);

        var review = await Service().RevertAsync(_page.Id, Ct);

        var text = _texts.Texts[_page.Id];
        Assert.Equal("Arranged: recognized", text.Text);
        Assert.Equal(PageTextSource.Ocr, text.Source);
        Assert.Equal(0.8, text.Confidence);
        Assert.Equal("formatted: layout", review.Text);
        Assert.False(review.IsEdited);
        Assert.NotNull(review.Words);
    }

    [Fact]
    public async Task RevertAsync_ThrowsWithoutLayout()
    {
        await _texts.SaveAsync(_page.Id, "edited", PageTextSource.UserEdited, null, Ct);

        await Assert.ThrowsAsync<InvalidOperationException>(() => Service().RevertAsync(_page.Id, Ct));
        Assert.Equal(PageTextSource.UserEdited, _texts.Texts[_page.Id].Source);
    }

    private PageReviewService Service()
    {
        return new PageReviewService(
            new FixedBookPageRepository([_page]),
            _texts,
            _layouts,
            _pictures,
            _extractor,
            new RecordingEditableTextFormatter(),
            _derivation);
    }

    /// <summary>Stores a recognized text and a layout whose one word has a confidence of 0.8.</summary>
    private void Recognized(string text, double confidence)
    {
        var box = new OcrBoundingBox(10, 10, 200, 20);
        var line = new OcrLine(text, box, 0.8, [new OcrWord(text, box, 0.8)]);

        _texts.Texts[_page.Id] = new PageText(_page.Id, text, PageTextSource.Ocr, confidence, DateTimeOffset.UnixEpoch);
        _layouts.Layouts[_page.Id] = new OcrResult(800, 1200, [new OcrBlock(box, [line])]);
    }
}
