using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Pipeline.Pictures;
using Bindery.Pipeline.Tests.Infrastructure;

namespace Bindery.Pipeline.Tests.Pictures;

/// <summary>Recognizing a picture across a double page (#102) from the pictures found on each page.</summary>
public sealed class PictureSpreadFinderTests
{
    private static readonly Guid _bookId = Guid.CreateVersion7();

    /// <summary>The lower part of the left page, up to the fold.</summary>
    private static readonly PictureRegion _lowerLeft = new(0.2, 0.5, 0.75, 0.42);

    /// <summary>The lower part of the right page, from the fold.</summary>
    private static readonly PictureRegion _lowerRight = new(0.05, 0.52, 0.8, 0.43);

    private readonly List<Page> _pages = [];
    private readonly InMemoryPagePictureRepository _pictures = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task FindAsync_PairsTwoHalvesThatMeetAtTheFold()
    {
        var (left, right) = AddDoublePage();
        var leftHalf = AddPicture(left, _lowerLeft);
        var rightHalf = AddPicture(right, _lowerRight);

        var spread = Assert.Single(await FindAsync());

        Assert.Equal(new PictureSpread(leftHalf, rightHalf), spread);
    }

    [Fact]
    public async Task FindAsync_PairsHalvesOfDifferentHeight()
    {
        var (left, right) = AddDoublePage();
        AddPicture(left, new PictureRegion(0.1, 0.71, 0.83, 0.25));
        AddPicture(right, new PictureRegion(0.04, 0.53, 0.91, 0.44));

        Assert.Single(await FindAsync());
    }

    [Fact]
    public async Task FindAsync_KeepsASmallPictureBesideAFullPageOneApart()
    {
        var (left, right) = AddDoublePage();
        AddPicture(left, new PictureRegion(0.24, 0.72, 0.69, 0.2));
        AddPicture(right, new PictureRegion(0.05, 0.03, 0.9, 0.93));

        Assert.Empty(await FindAsync());
    }

    [Theory]
    [InlineData(0.85, 0.05)]
    [InlineData(0.95, 0.15)]
    public async Task FindAsync_KeepsPicturesThatDoNotReachTheFoldApart(double leftRight, double rightLeft)
    {
        var (left, right) = AddDoublePage();
        AddPicture(left, _lowerLeft with { Width = leftRight - _lowerLeft.Left });
        AddPicture(right, _lowerRight with { Left = rightLeft });

        Assert.Empty(await FindAsync());
    }

    [Fact]
    public async Task FindAsync_KeepsPicturesAtDifferentHeightsApart()
    {
        var (left, right) = AddDoublePage();
        AddPicture(left, new PictureRegion(0.2, 0.05, 0.75, 0.35));
        AddPicture(right, _lowerRight);

        Assert.Empty(await FindAsync());
    }

    [Fact]
    public async Task FindAsync_PairsOnlyPagesOfTheSameCapture()
    {
        var (_, right) = AddDoublePage();
        var (nextLeft, _) = AddDoublePage();
        AddPicture(right, _lowerLeft);
        AddPicture(nextLeft, _lowerRight);

        Assert.Empty(await FindAsync());
    }

    [Fact]
    public async Task FindAsync_LeavesOutDismissedPictures()
    {
        var (left, right) = AddDoublePage();
        AddPicture(left, _lowerLeft, isDismissed: true);
        AddPicture(right, _lowerRight);

        Assert.Empty(await FindAsync());
    }

    [Fact]
    public async Task FindAsync_PairsAHalfWithItsBestMatchOnly()
    {
        var (left, right) = AddDoublePage();
        var half = AddPicture(left, new PictureRegion(0.2, 0.1, 0.75, 0.5));
        var best = AddPicture(right, new PictureRegion(0.05, 0.15, 0.8, 0.45));
        AddPicture(right, new PictureRegion(0.05, 0.3, 0.8, 0.6));

        var spread = Assert.Single(await FindAsync());

        Assert.Equal(new PictureSpread(half, best), spread);
    }

    [Fact]
    public async Task FindAsync_PairsSeveralPicturesOnOneDoublePage()
    {
        var (left, right) = AddDoublePage();
        var upperLeft = AddPicture(left, new PictureRegion(0.2, 0.05, 0.75, 0.35));
        var lowerLeft = AddPicture(left, _lowerLeft);
        var upperRight = AddPicture(right, new PictureRegion(0.05, 0.1, 0.8, 0.3));
        var lowerRight = AddPicture(right, _lowerRight);

        var spreads = await FindAsync();

        Assert.Equal(2, spreads.Count);
        Assert.Contains(new PictureSpread(upperLeft, upperRight), spreads);
        Assert.Contains(new PictureSpread(lowerLeft, lowerRight), spreads);
    }

    [Fact]
    public async Task FindAsync_PairsIllustrationPages()
    {
        var (left, right) = AddDoublePage(PageRole.Illustration, PageRole.Illustration);
        AddPicture(left, _lowerLeft);
        AddPicture(right, _lowerRight);

        Assert.Single(await FindAsync());
    }

    [Theory]
    [InlineData(PageRole.Contents)]
    [InlineData(PageRole.Skip)]
    public async Task FindAsync_LeavesOutPagesTheBookDoesNotShow(PageRole role)
    {
        var (left, right) = AddDoublePage(PageRole.Text, role);
        AddPicture(left, _lowerLeft);
        AddPicture(right, _lowerRight);

        Assert.Empty(await FindAsync());
    }

    [Fact]
    public async Task FindAsync_FindsNothingInABookOfSinglePages()
    {
        var page = new Page(Guid.CreateVersion7(), _bookId, Guid.CreateVersion7(), PageSide.Single, PageProcessingState.Completed, null);
        _pages.Add(page);
        AddPicture(page, _lowerLeft);
        AddPicture(page, _lowerRight);

        Assert.Empty(await FindAsync());
    }

    private async Task<IReadOnlyList<PictureSpread>> FindAsync()
    {
        var finder = new PictureSpreadFinder(new FixedBookPageRepository(_pages), _pictures);

        return await finder.FindAsync(_bookId, Token);
    }

    private (Page Left, Page Right) AddDoublePage(PageRole leftRole = PageRole.Text, PageRole rightRole = PageRole.Text)
    {
        var capture = Guid.CreateVersion7();
        var left = new Page(Guid.CreateVersion7(), _bookId, capture, PageSide.Left, PageProcessingState.Completed, null, leftRole);
        var right = new Page(Guid.CreateVersion7(), _bookId, capture, PageSide.Right, PageProcessingState.Completed, null, rightRole);
        _pages.Add(left);
        _pages.Add(right);

        return (left, right);
    }

    private PagePicture AddPicture(Page page, PictureRegion region, bool isDismissed = false)
    {
        var picture = new PagePicture(Guid.CreateVersion7(), page.Id, region, PictureSource.Suggested, isDismissed);
        _pictures.Pictures.Add(picture);

        return picture;
    }
}
