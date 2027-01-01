using Bindery.Core.Text;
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

        Assert.Same(text, PicturePlacement.Insert(text));
    }

    [Fact]
    public void Insert_PlacesEachPictureAtItsPosition()
    {
        var first = Guid.CreateVersion7();
        var second = Guid.CreateVersion7();
        var text = Text() with { Pictures = [new BookPicture(first, _page, 0), new BookPicture(second, _page, 2)] };

        var placed = PicturePlacement.Insert(text);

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

        var placed = PicturePlacement.Insert(text);

        Assert.Equal([null, first, second, null, null, last], placed.Paragraphs.Select(paragraph => paragraph.PictureId));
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
