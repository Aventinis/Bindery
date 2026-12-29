using Bindery.Core.Text;
using Bindery.Text.PostProcessing;

namespace Bindery.Text.Tests.PostProcessing;

public sealed class HeadingFinderTests
{
    [Fact]
    public void Find_MarksACentredLineInABlockOfItsOwn()
    {
        var lines = new[] { Lines.Centred("Chapter Two"), Lines.Indented("The morning came", block: 1), Lines.Full("with rain.", block: 1) };

        Assert.Equal([true, false, false], HeadingFinder.Find(lines));
    }

    [Fact]
    public void Find_MarksLinesTheTextMarksAsHeadings()
    {
        var lines = new[]
        {
            new TextLine("Chapter Two", 0, null, IsHeading: true),
            Lines.Plain("The morning came", block: 1),
            Lines.Plain("with rain.", block: 1),
        };

        Assert.Equal([true, false, false], HeadingFinder.Find(lines));
    }

    [Fact]
    public void Find_MarksALargeLineInABlockOfItsOwn()
    {
        var lines = new[] { Lines.At("The Silver Lake", 0, indent: 0, rightGap: 10, height: 2), Lines.Full("The morning came", block: 1) };

        Assert.Equal([true, false], HeadingFinder.Find(lines));
    }

    [Fact]
    public void Find_ComparesTheSizeWithTheTextAroundIt()
    {
        // Taken at an angle: the text near the camera looks a third larger than the page's typical text.
        var lines = new[]
        {
            Lines.At("The morning came", 0, indent: 0, rightGap: 0, height: 1.35),
            Lines.At("and went.", 0, indent: 0, rightGap: 15, height: 1.35),
            Lines.At("Then evening", 1, indent: 0, rightGap: 14, height: 1.4),
            Lines.At("The night was long", 2, indent: 0, rightGap: 0, height: 1.4),
            Lines.At("and cold.", 2, indent: 0, rightGap: 15, height: 1.4),
        };

        Assert.All(HeadingFinder.Find(lines), Assert.False);
    }

    [Fact]
    public void Find_NeverMarksALineInsideALongBlock()
    {
        // A short line of dialogue, indented so far that it looks centred.
        var lines = new[]
        {
            Lines.Full("The morning came and went without a word"),
            Lines.Full("from anyone in the house at all."),
            Lines.Centred("‘Stop!’"),
            Lines.Indented("Nobody moved."),
        };

        Assert.All(HeadingFinder.Find(lines), Assert.False);
    }

    [Fact]
    public void Find_MarksNothingWithoutPositions()
    {
        var lines = new[] { Lines.Plain("Chapter Two"), Lines.Plain("The morning came", block: 1) };

        Assert.All(HeadingFinder.Find(lines), Assert.False);
    }

    [Fact]
    public void Find_ReturnsNothingForNoLines()
    {
        Assert.Empty(HeadingFinder.Find(Array.Empty<TextLine>()));
    }
}
