using Bindery.Imaging.Preparation;
using SkiaSharp;

namespace Bindery.Imaging.Tests.Preparation;

public sealed class FacingPageTextTests
{
    private const int CellSize = 8;
    private const int ImageWidth = 800;

    private readonly TurnedFrame _frame = new(ImageWidth, 1000, 0);

    [Fact]
    public void Remove_DropsTextCutByTheImageEdge()
    {
        var main = Block(200, 600);
        var facing = Block(4, 40);

        var kept = FacingPageText.Remove([.. facing, .. main], _frame, ImageWidth, CellSize);

        Assert.Equal(main.Count, kept.Count);
        Assert.All(kept, cell => Assert.True(cell.X >= 200));
    }

    [Fact]
    public void Remove_KeepsASeparateColumnInsideThePage()
    {
        var titles = Block(150, 450);
        var pageNumbers = Block(600, 640);

        var kept = FacingPageText.Remove([.. titles, .. pageNumbers], _frame, ImageWidth, CellSize);

        Assert.Equal(titles.Count + pageNumbers.Count, kept.Count);
    }

    [Fact]
    public void Remove_KeepsTheMainTextEvenWhenItTouchesTheEdge()
    {
        var main = Block(4, 700);

        var kept = FacingPageText.Remove(main, _frame, ImageWidth, CellSize);

        Assert.Equal(main.Count, kept.Count);
    }

    [Fact]
    public void Remove_KeepsTextAtTheEdgeThatIsCloseToTheMainText()
    {
        // Two cells apart: the same lines, not the facing page.
        var main = Block(36, 600);
        var start = Block(4, 20);

        var kept = FacingPageText.Remove([.. start, .. main], _frame, ImageWidth, CellSize);

        Assert.Equal(start.Count + main.Count, kept.Count);
    }

    /// <summary>Cell centres of lines of text from <paramref name="left"/> to <paramref name="right"/>.</summary>
    private static List<SKPoint> Block(int left, int right)
    {
        var cells = new List<SKPoint>();

        for (var y = 100; y < 900; y += 3 * CellSize)
        {
            for (var x = left; x <= right; x += CellSize)
            {
                cells.Add(new SKPoint(x, y));
            }
        }

        return cells;
    }
}
