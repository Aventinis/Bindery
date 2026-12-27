using Bindery.Pipeline.Export;

namespace Bindery.Pipeline.Tests.Export;

public sealed class ExportFileNameTests
{
    [Theory]
    [InlineData("The Silver Lake", "The Silver Lake.epub")]
    [InlineData("Anna: A/B \"Story\" <1>?", "Anna AB Story 1.epub")]
    [InlineData("  Über   den\tSee  ", "Über den See.epub")]
    [InlineData("Notes...", "Notes.epub")]
    [InlineData("???", "book.epub")]
    [InlineData("", "book.epub")]
    public void From_MakesAFileNameFromTheTitle(string title, string expected)
    {
        Assert.Equal(expected, ExportFileName.From(title));
    }

    [Fact]
    public void From_ShortensALongTitle()
    {
        var name = ExportFileName.From(new string('a', 200));

        Assert.Equal(ExportFileName.MaxLength + ".epub".Length, name.Length);
    }
}
