using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Core.Text;
using Bindery.Pipeline.Pictures;
using Bindery.Pipeline.Text;

namespace Bindery.Pipeline.Tests.Text;

public sealed class PicturePlacementTests
{
    private static readonly Guid _page = Guid.CreateVersion7();
    private static readonly RemovedLine _label = new(_page, "River", RemovedLineReason.Picture);

    [Fact]
    public void Insert_ReturnsTheTextWithoutPicturesUnchanged()
    {
        var text = Text();

        Assert.Same(text, PicturePlacement.Insert(text, []));
    }

    [Fact]
    public void Insert_PlacesEachPictureAtItsPosition()
    {
        var first = Guid.CreateVersion7();
        var second = Guid.CreateVersion7();
        var text = Text() with { Pictures = [new BookPicture(first, _page, 0), new BookPicture(second, _page, 2)] };

        var placed = PicturePlacement.Insert(text, []);

        Assert.Equal([first, null, null, second, null], placed.Paragraphs.Select(paragraph => paragraph.PictureId));
        Assert.Equal(["", "a", "b", "", "c"], placed.Paragraphs.Select(paragraph => paragraph.Text));
        Assert.All(
            placed.Paragraphs.Where(paragraph => paragraph.PictureId is not null),
            paragraph => Assert.Equal(TextParagraphKind.Illustration, paragraph.Kind));
        Assert.Empty(placed.Pictures);
        Assert.Equal([_label], placed.RemovedLines);
    }

    [Fact]
    public void Insert_KeepsTheOrderOfPicturesAtTheSamePositionAndPutsLateOnesLast()
    {
        var first = Guid.CreateVersion7();
        var second = Guid.CreateVersion7();
        var last = Guid.CreateVersion7();
        var text = Text() with
        {
            Pictures = [new BookPicture(first, _page, 1), new BookPicture(second, _page, 1), new BookPicture(last, _page, 9)],
        };

        var placed = PicturePlacement.Insert(text, []);

        Assert.Equal([null, first, second, null, null, last], placed.Paragraphs.Select(paragraph => paragraph.PictureId));
    }

    [Fact]
    public void Insert_PlacesAPictureAcrossADoublePageOnceAtItsLeftHalf()
    {
        var rightPage = Guid.CreateVersion7();
        var spread = Spread(_page, rightPage);
        var text = Text() with
        {
            Pictures = [new BookPicture(spread.Left.Id, _page, 1), new BookPicture(spread.Right.Id, rightPage, 3)],
        };

        var placed = PicturePlacement.Insert(text, [spread]);

        Assert.Equal([null, spread.Left.Id, null, null], placed.Paragraphs.Select(paragraph => paragraph.PictureId));
    }

    [Fact]
    public void Insert_KeepsTheRightHalfWhenTheLeftHalfIsNotPlaced()
    {
        var rightPage = Guid.CreateVersion7();
        var spread = Spread(_page, rightPage);
        var text = Text() with { Pictures = [new BookPicture(spread.Right.Id, rightPage, 3)] };

        var placed = PicturePlacement.Insert(text, [spread]);

        Assert.Equal([null, null, null, spread.Right.Id], placed.Paragraphs.Select(paragraph => paragraph.PictureId));
    }

    private static PictureSpread Spread(Guid leftPage, Guid rightPage)
    {
        var left = new PagePicture(Guid.CreateVersion7(), leftPage, new PictureRegion(0.2, 0.5, 0.75, 0.4), PictureSource.Suggested);
        var right = new PagePicture(Guid.CreateVersion7(), rightPage, new PictureRegion(0.05, 0.5, 0.8, 0.4), PictureSource.Suggested);

        return new PictureSpread(left, right);
    }

    private static BookText Text()
    {
        return new BookText(
            [
                new TextParagraph(_page, "a", TextParagraphKind.Paragraph),
                new TextParagraph(_page, "b", TextParagraphKind.Paragraph),
                new TextParagraph(_page, "c", TextParagraphKind.Paragraph),
            ],
            [_label]);
    }
}
