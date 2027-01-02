using Bindery.Core.Ocr;
using Bindery.Text.ReadingOrder;

namespace Bindery.Text.Tests.ReadingOrder;

/// <summary>
/// Pieces shaped like those measured on pages bent towards the gutter: words about 40 px high, the copy at the split
/// lying some pixels off its twin and covering 85 % of it.
/// </summary>
public sealed class RepeatedWordsTests
{
    private const int WordHeight = 40;

    [Fact]
    public void Remove_DropsTheCopyAtTheStartOfTheRightPiece()
    {
        var left = Piece(Word("a", 70, 1741), Word("quiet", 160, 1742), Word("harbour", 280, 1744, 72));
        var right = Piece(Word("harbour", 291, 1746, 72), Word("town", 380, 1751), Word("slept.", 470, 1747));

        var lines = RepeatedWords.Remove([left, right]);

        Assert.Equal(2, lines.Count);
        Assert.Equal("a quiet harbour", lines[0].Text);
        Assert.Equal("town slept.", lines[1].Text);
        Assert.Equal(380, lines[1].Bounds.Left);
        Assert.Equal(2, lines[1].Words.Count);
    }

    [Fact]
    public void Remove_IgnoresCaseAndPunctuationOfTheCopies()
    {
        var left = Piece(Word("over", 70, 500), Word("there,", 160, 500, 72));
        var right = Piece(Word("There", 170, 502, 70), Word("again", 260, 502));

        var lines = RepeatedWords.Remove([left, right]);

        Assert.Equal("over there,", lines[0].Text);
        Assert.Equal("again", lines[1].Text);
    }

    [Fact]
    public void Remove_KeepsTheLongerReadingOfAWordReadInPartOnTheLeft()
    {
        var left = Piece(Word("they", 70, 500), Word("lan", 160, 500, 40));
        var right = Piece(Word("lanterns", 160, 503, 80), Word("shone", 260, 503));

        var lines = RepeatedWords.Remove([left, right]);

        Assert.Equal("they", lines[0].Text);
        Assert.Equal(150, lines[0].Bounds.Right);
        Assert.Equal("lanterns shone", lines[1].Text);
    }

    [Fact]
    public void Remove_KeepsTheLongerReadingOfAWordReadInPartOnTheRight()
    {
        var left = Piece(Word("the", 70, 500), Word("lanterns", 160, 500, 110));
        var right = Piece(Word("terns", 200, 503, 70), Word("shone", 300, 503));

        var lines = RepeatedWords.Remove([left, right]);

        Assert.Equal("the lanterns", lines[0].Text);
        Assert.Equal("shone", lines[1].Text);
    }

    [Fact]
    public void Remove_LeavesOutAPieceThatHeldOnlyTheCopy()
    {
        var left = Piece(Word("by", 70, 500), Word("night", 160, 500, 72));
        var right = Piece(Word("night", 170, 503, 70));

        var lines = RepeatedWords.Remove([left, right]);

        var line = Assert.Single(lines);
        Assert.Equal("by night", line.Text);
    }

    [Fact]
    public void Remove_KeepsDifferentWordsThatOverlap()
    {
        var left = Piece(Word("a", 70, 500), Word("word", 160, 500, 72));
        var right = Piece(Word("ward", 170, 503, 70), Word("next", 260, 503));

        Assert.Equal(["a word", "ward next"], Texts(RepeatedWords.Remove([left, right])));
    }

    [Fact]
    public void Remove_KeepsAShortPartThatMerelyStartsTheWord()
    {
        var left = Piece(Word("in", 70, 500), Word("an", 160, 500, 30));
        var right = Piece(Word("answer", 160, 503, 80), Word("came", 260, 503));

        Assert.Equal(["in an", "answer came"], Texts(RepeatedWords.Remove([left, right])));
    }

    [Fact]
    public void Remove_KeepsADropCapBesideTheFirstWord()
    {
        var dropCap = Piece(Word("Tall", 100, 900, 60, 95));
        var line = Piece(Word("tall", 130, 950, 80), Word("grass", 230, 950));

        Assert.Equal(["Tall", "tall grass"], Texts(RepeatedWords.Remove([dropCap, line])));
    }

    [Fact]
    public void Remove_KeepsTheSameWordInTheLineBelow()
    {
        var upper = Piece(Word("the", 70, 500), Word("sea", 160, 500, 60));
        var lower = Piece(Word("sea", 165, 545, 60), Word("rose", 260, 545));

        Assert.Equal(["the sea", "sea rose"], Texts(RepeatedWords.Remove([upper, lower])));
    }

    [Fact]
    public void Remove_KeepsTheLinesIfTheCopyCannotBeCutFromTheText()
    {
        var left = Piece(Word("a", 70, 500), Word("harbour", 160, 500, 72));
        var right = new OcrLine(
            "harbourtown",
            Box(170, 503, 160),
            0.9,
            [Word("harbour", 170, 503, 70), Word("town", 250, 503)]);

        Assert.Equal(["a harbour", "harbourtown"], Texts(RepeatedWords.Remove([left, right])));
    }

    [Fact]
    public void Remove_KeepsLinesWithoutWords()
    {
        var line = new OcrLine("plain", Box(70, 500, 200), 0.9, []);

        Assert.Equal(["plain"], Texts(RepeatedWords.Remove([line])));
    }

    private static string[] Texts(List<OcrLine> lines)
    {
        return [.. lines.Select(line => line.Text)];
    }

    private static OcrLine Piece(params OcrWord[] words)
    {
        var left = words.Min(word => word.Bounds.Left);
        var top = words.Min(word => word.Bounds.Top);
        var right = words.Max(word => word.Bounds.Right);
        var bottom = words.Max(word => word.Bounds.Bottom);
        var text = string.Join(' ', words.Select(word => word.Text));

        return new OcrLine(text, new OcrBoundingBox(left, top, right - left, bottom - top), 0.9, words);
    }

    private static OcrWord Word(string text, int left, int top, int width = 80, int height = WordHeight)
    {
        return new OcrWord(text, new OcrBoundingBox(left, top, width, height), 0.9);
    }

    private static OcrBoundingBox Box(int left, int top, int width)
    {
        return new OcrBoundingBox(left, top, width, WordHeight);
    }
}
