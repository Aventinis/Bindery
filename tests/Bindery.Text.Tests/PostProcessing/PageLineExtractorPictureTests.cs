using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Core.Text;
using Bindery.Text.PostProcessing;
using static Bindery.Text.Tests.PostProcessing.Layouts;

namespace Bindery.Text.Tests.PostProcessing;

/// <summary>Synthetic layouts (<see cref="Layouts"/>) with a map from row 5 to row 12 between the text.</summary>
public sealed class PageLineExtractorPictureTests
{
    private static readonly PictureRegion _map = new(0.1, Top(5) / 1200.0, 0.8, (Top(13) - Top(5)) / 1200.0);

    private readonly PageLineExtractor _extractor = new();
    private readonly Guid _pageId = Guid.CreateVersion7();

    [Fact]
    public void FromLayout_LeavesOutTheLabelsWithinAPictureAndPlacesIt()
    {
        var picture = Picture(_map);

        var page = _extractor.FromLayout(_pageId, PageWithMap(), [picture]);

        Assert.Equal(6, page.Lines.Count);
        Assert.DoesNotContain(page.Lines, line => line.Text is "River" or "Old mill");
        Assert.Equal(new PageLinePicture(picture.Id, 3), Assert.Single(page.Pictures));
        Assert.Equal(
            [new RemovedLine(_pageId, "River", RemovedLineReason.Picture), new RemovedLine(_pageId, "Old mill", RemovedLineReason.Picture)],
            page.RemovedLines);
    }

    [Fact]
    public void FromLayout_IgnoresADismissedPicture()
    {
        var page = _extractor.FromLayout(_pageId, PageWithMap(), [Picture(_map) with { IsDismissed = true }]);

        Assert.Equal(8, page.Lines.Count);
        Assert.Empty(page.Pictures);
        Assert.Empty(page.RemovedLines);
    }

    [Fact]
    public void FromLayout_PlacesAPictureBelowAllLinesAfterThem()
    {
        var picture = Picture(_map with { Top = 0.8, Height = 0.15 });

        var page = _extractor.FromLayout(_pageId, PageWithMap(), [picture]);

        Assert.Equal(new PageLinePicture(picture.Id, page.Lines.Count), Assert.Single(page.Pictures));
    }

    [Fact]
    public void FromLayout_WithoutPicturesKeepsEveryLine()
    {
        var page = _extractor.FromLayout(_pageId, PageWithMap());

        Assert.Equal(8, page.Lines.Count);
        Assert.Empty(page.Pictures);
    }

    [Fact]
    public void FromText_KeepsTheTextAndPlacesAPictureByTheHalfOfThePage()
    {
        var upper = Picture(_map);
        var lower = Picture(_map with { Top = 0.7, Height = 0.2 });

        var page = _extractor.FromText(_pageId, "The boat drifted.\nRiver\nAnna waited.", PageWithMap(), [lower, upper]);

        Assert.Equal(["The boat drifted.", "River", "Anna waited."], page.Lines.Select(line => line.Text));
        Assert.Equal([new PageLinePicture(upper.Id, 0), new PageLinePicture(lower.Id, 3)], page.Pictures);
        Assert.Empty(page.RemovedLines);
    }

    /// <summary>Three lines of text, a map with two labels and a line of text that runs into it, three more lines.</summary>
    private static Core.Ocr.OcrResult PageWithMap()
    {
        return Page(
            Line("The boat drifted slowly towards the", 100, 0, 700),
            Line("shore and stopped in the soft sand", 100, 1, 700),
            Line("at last.", 100, 2, 260),
            Line("River", 300, 7, 380),
            Line("Old mill", 450, 9, 560),
            Line("the path runs along the water here", 120, 11, 680),
            Line("Nobody on the beach saw it come", 130, 14, 700),
            Line("in until the keel scraped the sand.", 100, 15, 700));
    }

    private PagePicture Picture(PictureRegion region)
    {
        return new PagePicture(Guid.CreateVersion7(), _pageId, region, PictureSource.Suggested);
    }
}
