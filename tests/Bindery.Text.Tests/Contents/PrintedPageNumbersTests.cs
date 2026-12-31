using Bindery.Core.Text;
using Bindery.Text.Contents;

namespace Bindery.Text.Tests.Contents;

public sealed class PrintedPageNumbersTests
{
    private readonly List<Guid> _pages = [.. Enumerable.Range(0, 6).Select(_ => Guid.CreateVersion7())];

    [Fact]
    public void Of_ReadsThePageNumbersLeftOutOfTheBookText()
    {
        var numbers = PrintedPageNumbers.Of(_pages, [Number(0, "10"), Number(1, "l1"), new RemovedLine(_pages[2], "THE LAKE", RemovedLineReason.RunningHeader)]);

        Assert.Equal(10, numbers[_pages[0]]);
        Assert.Equal(11, numbers[_pages[1]]);
    }

    [Fact]
    public void Of_GivesAPageWithoutNumberTheOneItsNeighboursAgreeOn()
    {
        var numbers = PrintedPageNumbers.Of(_pages, [Number(0, "10"), Number(3, "13")]);

        Assert.Equal(11, numbers[_pages[1]]);
        Assert.Equal(12, numbers[_pages[2]]);
    }

    [Fact]
    public void Of_LeavesAPageOpenWhoseNeighboursDisagree()
    {
        var numbers = PrintedPageNumbers.Of(_pages, [Number(0, "10"), Number(2, "20")]);

        Assert.False(numbers.ContainsKey(_pages[1]));
    }

    [Fact]
    public void Of_TakesTheNumberOfAnAdjacentPageAtTheEdgeOfTheNumbers()
    {
        var numbers = PrintedPageNumbers.Of(_pages, [Number(4, "15")]);

        Assert.Equal(16, numbers[_pages[5]]);
        Assert.Equal(14, numbers[_pages[3]]);
        Assert.False(numbers.ContainsKey(_pages[2]));
    }

    [Fact]
    public void Of_IgnoresRomanNumbers()
    {
        Assert.Empty(PrintedPageNumbers.Of(_pages, [Number(0, "xi")]));
    }

    private RemovedLine Number(int page, string text)
    {
        return new RemovedLine(_pages[page], text, RemovedLineReason.PageNumber);
    }
}
