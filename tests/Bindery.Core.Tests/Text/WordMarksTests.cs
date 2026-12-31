using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Core.Ocr;
using Bindery.Core.Text;

namespace Bindery.Core.Tests.Text;

public sealed class WordMarksTests
{
    private static readonly OcrBoundingBox _first = new(10, 10, 50, 20);
    private static readonly OcrBoundingBox _second = new(10, 40, 50, 20);
    private static readonly OcrBoundingBox _third = new(10, 70, 50, 20);

    [Fact]
    public void Find_MarksWordsReadWithLowConfidence()
    {
        var review = Review(("Haus", 0.3, _first), ("Garten", 0.9, _second));

        var mark = Assert.Single(WordMarks.Find(review, [], "Das Haus und der Garten"));

        Assert.Equal("Haus", mark.Word);
        Assert.Equal(WordMarkKind.Uncertain, mark.Kind);
        Assert.Null(mark.Suggestion);
        Assert.Equal([_first], mark.Boxes);
    }

    [Fact]
    public void Find_PutsSuggestionsFirstAndMarksEachWordOnce()
    {
        var review = Review(("Haus", 0.3, _first), ("Madchen", 0.2, _second), ("Madchen", 0.95, _third));
        WordSuggestion[] suggestions = [new("Madchen", "Mädchen")];

        var marks = WordMarks.Find(review, suggestions, "Das Madchen im Haus. Madchen");

        Assert.Equal(["Madchen", "Haus"], marks.Select(mark => mark.Word));
        Assert.Equal(WordMarkKind.Suggestion, marks[0].Kind);
        Assert.Equal("Mädchen", marks[0].Suggestion);
        Assert.Equal([_second, _third], marks[0].Boxes);
        Assert.Equal(WordMarkKind.Uncertain, marks[1].Kind);
    }

    [Fact]
    public void Find_BoxesOfAnUncertainWordAreOnlyItsUncertainOccurrences()
    {
        var review = Review(("und", 0.3, _first), ("und", 0.99, _second));

        Assert.Equal([_first], Assert.Single(WordMarks.Find(review, [], "und und")).Boxes);
    }

    [Fact]
    public void Find_LeavesOutWordsNoLongerInTheText()
    {
        var review = Review(("Haus", 0.3, _first));
        WordSuggestion[] suggestions = [new("Madchen", "Mädchen")];

        Assert.Empty(WordMarks.Find(review, suggestions, "Das Mädchen im Hause"));
    }

    [Fact]
    public void Find_MarksNothingOnAPageTheUserEdited()
    {
        var review = Review(("Haus", 0.3, _first)) with { Source = PageTextSource.UserEdited };

        Assert.Empty(WordMarks.Find(review, [new WordSuggestion("Haus", "Hans")], "Haus"));
    }

    [Fact]
    public void Find_ListsSuggestionsWithoutAPlaceWhenThePageHasNoWords()
    {
        var review = Review() with { Words = null };

        var mark = Assert.Single(WordMarks.Find(review, [new WordSuggestion("Madchen", "Mädchen")], "Madchen"));

        Assert.Empty(mark.Boxes);
    }

    [Fact]
    public void Find_SkipsWordsThatWereOnlyPunctuation()
    {
        var review = Review(("", 0.1, _first));

        Assert.Empty(WordMarks.Find(review, [], "– und"));
    }

    [Fact]
    public void FindIn_ReturnsWhereTheMarkedWordStands()
    {
        var mark = new WordMark("Haus", WordMarkKind.Uncertain, null, []);

        Assert.Equal(4, mark.FindIn("Das Haus"));
    }

    private static PageReview Review(params (string Text, double? Confidence, OcrBoundingBox Bounds)[] words)
    {
        var page = new Page(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), PageSide.Left, PageProcessingState.Completed, null);
        var reviewWords = words.Select(word => new ReviewWord(word.Text, word.Confidence, word.Bounds)).ToList();

        return new PageReview(page, "text", PageTextSource.Ocr, 0.9, CanRevert: true, new ReviewWords(new PixelSize(100, 100), reviewWords));
    }
}
