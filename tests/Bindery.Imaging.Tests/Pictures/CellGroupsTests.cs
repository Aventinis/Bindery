using Bindery.Imaging.Pictures;

namespace Bindery.Imaging.Tests.Pictures;

public sealed class CellGroupsTests
{
    private const int Columns = 12;
    private const int Rows = 6;

    [Fact]
    public void Find_JoinsCellsAcrossSmallGaps()
    {
        var cells = Cells((1, 1), (2, 1), (4, 1), (4, 2));

        var group = Assert.Single(CellGroups.Find(cells, Columns, Rows, closing: 2));

        Assert.Equal(new CellBox(1, 1, 4, 2, 4), group);
    }

    [Fact]
    public void Find_KeepsAGroupAtTheEdgeAsItIs()
    {
        var cells = Cells((0, 0), (1, 0), (0, 1), (1, 1));

        Assert.Equal(new CellBox(0, 0, 1, 1, 4), Assert.Single(CellGroups.Find(cells, Columns, Rows, closing: 2)));
    }

    [Fact]
    public void Find_KeepsDistantCellsApart()
    {
        var cells = Cells((0, 0), (1, 0), (10, 4), (11, 4));

        var groups = CellGroups.Find(cells, Columns, Rows, closing: 1);

        Assert.Equal(2, groups.Count);
        Assert.Contains(groups, group => group.Left == 0 && group.Right == 1);
        Assert.Contains(groups, group => group.Left == 10 && group.Right == 11);
    }

    [Fact]
    public void Find_WithoutClosingKeepsTouchingCellsTogetherOnly()
    {
        var cells = Cells((1, 1), (3, 1));

        Assert.Equal(2, CellGroups.Find(cells, Columns, Rows, closing: 0).Count);
    }

    [Fact]
    public void Find_FindsNothingWithoutInk()
    {
        Assert.Empty(CellGroups.Find(new bool[Columns * Rows], Columns, Rows, closing: 2));
    }

    private static bool[] Cells(params (int Column, int Row)[] inked)
    {
        var cells = new bool[Columns * Rows];

        foreach (var (column, row) in inked)
        {
            cells[(row * Columns) + column] = true;
        }

        return cells;
    }
}
