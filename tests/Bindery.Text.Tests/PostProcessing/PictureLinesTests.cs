using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Core.Ocr;
using Bindery.Text.PostProcessing;
using static Bindery.Text.Tests.PostProcessing.Layouts;

namespace Bindery.Text.Tests.PostProcessing;

/// <summary>Synthetic layouts (<see cref="Layouts"/>) with a picture from row 5 to row 12.</summary>
public sealed class PictureLinesTests
{
    private static readonly PictureRegion _picture = new(0.1, Top(5) / 1200.0, 0.8, (Top(13) - Top(5)) / 1200.0);

    [Fact]
    public void Remove_LeavesOutShortLinesWithinAPicture()
    {
        var label = Line("River", 300, 7, 380);
        var layout = Page(Line("The boat drifted slowly towards the", 100, 0, 700), label);

        var (kept, removed) = PictureLines.Remove(layout, [Picture(_picture)]);

        Assert.Equal(label, Assert.Single(removed));
        Assert.Equal(["The boat drifted slowly towards the"], kept.Blocks.SelectMany(block => block.Lines).Select(line => line.Text));
    }

    [Fact]
    public void Remove_KeepsRunningTextWithinAPicture()
    {
        var layout = Page(Line("the boat drifted on beside the old mill", 100, 8, 400));

        var (kept, removed) = PictureLines.Remove(layout, [Picture(_picture)]);

        Assert.Empty(removed);
        Assert.Same(layout, kept);
    }

    [Fact]
    public void Remove_KeepsALineReadWithLowConfidenceAsALabelIfItIsShort()
    {
        var doubtful = Line("the boat drifted on beside", 100, 8, 400) with { Confidence = 0.3 };

        var (_, removed) = PictureLines.Remove(Page(doubtful), [Picture(_picture)]);

        Assert.Equal(doubtful, Assert.Single(removed));
    }

    [Fact]
    public void Remove_KeepsTheLastLineOfAParagraphThatRunsIntoAPicture()
    {
        var layout = Page(Line("the boat drifted on beside the old mill", 100, 6, 400), Line("at last.", 100, 7, 180));

        var (kept, removed) = PictureLines.Remove(layout, [Picture(_picture)]);

        Assert.Empty(removed);
        Assert.Same(layout, kept);
    }

    [Fact]
    public void Remove_LeavesOutAShortLineThatDoesNotStartBelowARunningLine()
    {
        var label = Line("Mill", 320, 7, 380);
        var layout = Page(Line("the boat drifted on beside the old mill", 100, 6, 400), label);

        var (_, removed) = PictureLines.Remove(layout, [Picture(_picture)]);

        Assert.Equal(label, Assert.Single(removed));
    }

    [Fact]
    public void Remove_KeepsShortLinesOutsideThePictures()
    {
        var layout = Page(Line("12", 380, 30, 420), Line("Chapter", 350, 2, 450));

        var (kept, removed) = PictureLines.Remove(layout, [Picture(_picture)]);

        Assert.Empty(removed);
        Assert.Same(layout, kept);
    }

    [Fact]
    public void Remove_DropsABlockThatHeldOnlyLabels()
    {
        var text = new OcrBlock(new OcrBoundingBox(100, Top(0), 600, 20), [Line("The boat drifted slowly towards the", 100, 0, 700)]);
        var labels = new OcrBlock(new OcrBoundingBox(300, Top(7), 100, 80), [Line("River", 300, 7, 380), Line("Mill", 300, 9, 360)]);

        var (kept, removed) = PictureLines.Remove(Page(text, labels), [Picture(_picture)]);

        Assert.Equal(2, removed.Count);
        Assert.Equal(text, Assert.Single(kept.Blocks));
    }

    [Fact]
    public void Shown_LeavesOutDismissedPicturesAndSortsFromTopToBottom()
    {
        var lower = Picture(_picture with { Top = 0.6 });
        var upper = Picture(_picture);
        var dismissed = Picture(_picture with { Top = 0.1 }) with { IsDismissed = true };

        Assert.Equal([upper, lower], PictureLines.Shown([lower, dismissed, upper]));
        Assert.Empty(PictureLines.Shown(null));
    }

    private static PagePicture Picture(PictureRegion region)
    {
        return new PagePicture(Guid.CreateVersion7(), Guid.CreateVersion7(), region, PictureSource.Suggested);
    }
}
