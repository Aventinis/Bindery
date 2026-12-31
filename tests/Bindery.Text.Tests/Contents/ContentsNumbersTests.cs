using Bindery.Core.Text;
using Bindery.Text.Contents;

namespace Bindery.Text.Tests.Contents;

public sealed class ContentsNumbersTests
{
    [Fact]
    public void Repair_RestoresHundredsTheEngineLost()
    {
        var repaired = ContentsNumbers.Repair(Entries(2, 25, 44, 68, 90, 9, 28, 48, 70, 92, 217, 240));

        Assert.Equal([2, 25, 44, 68, 90, 109, 128, 148, 170, 192, 217, 240], repaired.Select(entry => entry.PageNumber));
    }

    [Fact]
    public void Repair_KeepsTwoChaptersOnOnePage()
    {
        Assert.Equal([12, 12, 199, 199], ContentsNumbers.Repair(Entries(12, 12, 199, 99)).Select(entry => entry.PageNumber));
    }

    [Fact]
    public void Repair_KeepsANumberNoLostHundredsExplain()
    {
        Assert.Equal([150, 117, 160], ContentsNumbers.Repair(Entries(150, 117, 160)).Select(entry => entry.PageNumber));
    }

    [Fact]
    public void Repair_KeepsTheTitles()
    {
        var repaired = ContentsNumbers.Repair([new ContentsEntry("The Lake", 90), new ContentsEntry("The Storm", 9)]);

        Assert.Equal(new ContentsEntry("The Storm", 109), repaired[1]);
    }

    private static List<ContentsEntry> Entries(params int[] numbers)
    {
        return [.. numbers.Select(number => new ContentsEntry("Title", number))];
    }
}
