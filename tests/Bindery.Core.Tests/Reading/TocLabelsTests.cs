using Bindery.Core.Reading;

namespace Bindery.Core.Tests.Reading;

public sealed class TocLabelsTests
{
    private const string Indent = TocLabels.Indent;

    [Fact]
    public void For_ReturnsNothingWithoutEntries()
    {
        Assert.Empty(TocLabels.For([]));
    }

    [Fact]
    public void For_KeepsTheLabelsOfAFlatTableOfContents()
    {
        var entries = new[] { new TocEntry("The Lake", 0), new TocEntry("Chapter 1", 1), new TocEntry("Chapter 2", 2) };

        Assert.Equal(["The Lake", "Chapter 1", "Chapter 2"], TocLabels.For(entries));
    }

    [Fact]
    public void For_IndentsTheChaptersOfAPart()
    {
        var entries = new[] { new TocEntry("Part One", 0), new TocEntry("The Storm", 1, Depth: 1), new TocEntry("Epilogue", 2) };

        Assert.Equal(["Part One", Indent + "The Storm", "Epilogue"], TocLabels.For(entries));
    }

    [Fact]
    public void For_NamesThePartOfAChapterWhoseLabelRepeats()
    {
        var entries = new[]
        {
            new TocEntry("Part One", 0),
            new TocEntry("Chapter 1", 1, Depth: 1),
            new TocEntry("Chapter 2", 2, Depth: 1),
            new TocEntry("Part Two", 3),
            new TocEntry("Chapter 1", 4, Depth: 1),
        };

        Assert.Equal(
            ["Part One", Indent + "Chapter 1 (Part One)", Indent + "Chapter 2", "Part Two", Indent + "Chapter 1 (Part Two)"],
            TocLabels.For(entries));
    }

    [Fact]
    public void For_NumbersLabelsThatStillRepeat()
    {
        var entries = new[] { new TocEntry("Notes", 0), new TocEntry("Text", 1), new TocEntry("Notes", 2) };

        Assert.Equal(["Notes", "Text", "Notes (2)"], TocLabels.For(entries));
    }
}
