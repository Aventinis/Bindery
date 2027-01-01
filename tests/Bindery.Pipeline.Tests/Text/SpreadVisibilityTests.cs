using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Core.Text;
using Bindery.Pipeline.Pictures;
using Bindery.Pipeline.Text;

namespace Bindery.Pipeline.Tests.Text;

/// <summary>Which half of a picture across a double page the e-book leaves out (#102, #103).</summary>
public sealed class SpreadVisibilityTests
{
    private static readonly Guid _leftPage = Guid.CreateVersion7();
    private static readonly Guid _rightPage = Guid.CreateVersion7();
    private static readonly Guid[] _pageOrder = [_leftPage, _rightPage];

    private readonly PictureSpread _spread = new(
        new PagePicture(Guid.CreateVersion7(), _leftPage, new PictureRegion(0.05, 0.05, 0.9, 0.9), PictureSource.Suggested),
        new PagePicture(Guid.CreateVersion7(), _rightPage, new PictureRegion(0.05, 0.05, 0.9, 0.9), PictureSource.Suggested));

    [Fact]
    public void Decide_LeavesOutTheRightPictureWhenBothAreWithinTextPages()
    {
        var text = TextWith(_spread.Left, _spread.Right);

        var leftOut = SpreadVisibility.Decide([_spread], text, _pageOrder, Pages());

        Assert.Equal([_spread.Right.Id], leftOut.Pictures);
        Assert.Empty(leftOut.Pages);
    }

    [Fact]
    public void Decide_LeavesOutTheRightIllustrationPageWhenBothAreIllustrationPages()
    {
        var leftOut = SpreadVisibility.Decide([_spread], TextWith(), _pageOrder, Pages(_leftPage, _rightPage));

        Assert.Equal([_rightPage], leftOut.Pages);
    }

    [Fact]
    public void Decide_LeavesOutTheRightPictureBesideALeftIllustrationPage()
    {
        var text = TextWith(_spread.Right);

        var leftOut = SpreadVisibility.Decide([_spread], text, _pageOrder, Pages(_leftPage));

        Assert.Equal([_spread.Right.Id], leftOut.Pictures);
        Assert.Empty(leftOut.Pages);
    }

    [Fact]
    public void Decide_LeavesOutTheRightIllustrationPageBesideALeftPicture()
    {
        var text = TextWith(_spread.Left);

        var leftOut = SpreadVisibility.Decide([_spread], text, _pageOrder, Pages(_rightPage));

        Assert.Equal([_rightPage], leftOut.Pages);
    }

    [Fact]
    public void Decide_KeepsTheRightHalfWhenTheLeftHalfIsNotShown()
    {
        var text = TextWith(_spread.Right);

        var leftOut = SpreadVisibility.Decide([_spread], text, _pageOrder, Pages(_rightPage));

        Assert.Empty(leftOut.Pictures);
        Assert.Empty(leftOut.Pages);
    }

    [Fact]
    public void Decide_DoesNotShowAnIllustrationPageOutsideThePageOrder()
    {
        var leftOut = SpreadVisibility.Decide([_spread], TextWith(), [_rightPage], Pages(_leftPage, _rightPage));

        Assert.Empty(leftOut.Pages);
    }

    private static HashSet<Guid> Pages(params Guid[] pages)
    {
        return [.. pages];
    }

    private static BookText TextWith(params PagePicture[] pictures)
    {
        return new BookText([new TextParagraph(_leftPage, "The boat drifted.", TextParagraphKind.Paragraph)], [])
        {
            Pictures = [.. pictures.Select(picture => new BookPicture(picture.Id, picture.PageId, 1))],
        };
    }
}
