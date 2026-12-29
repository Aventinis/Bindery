using Bindery.Core.Models;
using Bindery.Core.Ocr;
using Bindery.Text.PageRoles;

namespace Bindery.Text.Tests.PageRoles;

public sealed class PageRoleClassifierTests
{
    private const int LineHeight = 30;
    private const int Pitch = 45;

    private readonly PageRoleClassifier _classifier = new();

    [Fact]
    public void Suggest_KeepsAPageOfRunningTextAsText()
    {
        var lines = Enumerable.Range(0, 30).Select(index => RunningLine(Row(index))).ToList();
        lines.Add(Line(Row(31), ("117", 480, 45)));

        Assert.Equal(PageRole.Text, Suggest(lines));
    }

    [Fact]
    public void Suggest_KeepsABlankPageAsText()
    {
        Assert.Equal(PageRole.Text, _classifier.Suggest(OcrResult.Empty(1000, 1500)));
    }

    [Fact]
    public void Suggest_KeepsTheEndOfAChapterAsText()
    {
        Assert.Equal(PageRole.Text, Suggest([RunningLine(Row(0)), Line(Row(1), ("and", 100, 90), ("so", 200, 50), ("on.", 260, 70))]));
    }

    [Fact]
    public void Suggest_KeepsATitlePageAsText()
    {
        Assert.Equal(PageRole.Text, Suggest(
        [
            Centred("A", 120, 1), Centred("Book", 220, 1), Centred("of", 320, 1), Centred("Titles", 420, 1),
            Centred("Book one of three", 600, 4), Centred("Some Author", 800, 2), Centred("Publisher", 1300, 1),
        ]));
    }

    [Fact]
    public void Suggest_KeepsADedicationAsText()
    {
        Assert.Equal(PageRole.Text, Suggest([Centred("For my parents,", 500, 3), Centred("who read to me", 560, 3)]));
    }

    [Fact]
    public void Suggest_KeepsAPoemOfShortLinesAsText()
    {
        var lines = Enumerable.Range(0, 12)
            .Select(index => Line(Row(index), ("Short", 300, 90), ("verse", 400, 90 + (index % 3 * 20))))
            .ToList();

        Assert.Equal(PageRole.Text, Suggest(lines));
    }

    [Fact]
    public void Suggest_KeepsAnIndexInTwoColumnsAsText()
    {
        var lines = Enumerable.Range(0, 20)
            .SelectMany(index => new[]
            {
                Line(Row(index), ("Entry,", 100, 110), ("12,", 220, 50), ("48", 280, 40)),
                Line(Row(index), ("Other,", 560, 110), ("7,", 680, 35), ("93", 725, 40)),
            })
            .ToList();

        Assert.Equal(PageRole.Text, Suggest(lines));
    }

    [Fact]
    public void Suggest_KeepsRunningTextWithNumbersAtTheEndOfLinesAsText()
    {
        var lines = Enumerable.Range(0, 20)
            .Select(index => Line(Row(index), ("It", 100, 40), ("happened", 150, 160), ("in", 320, 40), ("the", 370, 60), ("year", 440, 80), ("1984", 530, 90)))
            .ToList();

        Assert.Equal(PageRole.Text, Suggest(lines));
    }

    [Fact]
    public void Suggest_RecognizesContentsWithPageNumbersAtTheEndOfTheLine()
    {
        var lines = Enumerable.Range(0, 10)
            .Select(index => Line(Row(index), ("Chapter", 100, 140), ("title", 250, 90), ((index * 20 + 7).ToString(), 860, 50)))
            .ToList();

        Assert.Equal(PageRole.Contents, Suggest(lines));
    }

    [Fact]
    public void Suggest_RecognizesContentsWithDotLeaders()
    {
        var lines = Enumerable.Range(0, 8)
            .Select(index => Line(Row(index), ("Title", 100, 100), ("..................", 210, 630), ((index * 20 + 7).ToString(), 860, 50)))
            .ToList();

        Assert.Equal(PageRole.Contents, Suggest(lines));
    }

    [Fact]
    public void Suggest_RecognizesContentsWhosePageNumbersAreAPieceOfTheirOwnShiftedByTheCurve()
    {
        // Titles of two lines each; the number column beside them, shifted by the curve near the gutter.
        var lines = new List<OcrLine>();

        for (var entry = 0; entry < 7; entry++)
        {
            var top = 100 + (entry * 3 * Pitch);
            lines.Add(Line(top, ("Chapter", 100, 140), ("one", 250, 70)));
            lines.Add(Line(top + Pitch, ("A", 100, 25), ("title", 135, 90)));
            lines.Add(Line(top + Pitch + (entry * 5), ($"l{entry}3", 860, 50)));
        }

        Assert.Equal(PageRole.Contents, Suggest(lines));
    }

    [Fact]
    public void Suggest_RecognizesContentsWithRomanPageNumbers()
    {
        string[] numbers = ["vii", "ix", "xi", "xiii", "xv", "xvii"];
        var lines = numbers.Select((number, index) => Line(Row(index), ("Preface", 100, 150), (number, 860, 50))).ToList();

        Assert.Equal(PageRole.Contents, Suggest(lines));
    }

    [Fact]
    public void Suggest_KeepsAFewEntriesAmongRunningTextAsText()
    {
        var lines = Enumerable.Range(0, 20).Select(index => RunningLine(Row(index))).ToList();
        lines.AddRange(Enumerable.Range(20, 4).Select(index => Line(Row(index), ("Title", 100, 100), ("12", 860, 40))));

        Assert.Equal(PageRole.Text, Suggest(lines));
    }

    [Fact]
    public void Suggest_RecognizesAMapWithScatteredLabels()
    {
        (int Left, int Top)[] places = [(80, 90), (620, 160), (300, 400), (750, 520), (120, 700), (520, 820), (820, 1000), (260, 1180), (640, 1320), (90, 1400)];
        var lines = places.Select(place => Line(place.Top, ("Town", place.Left, 80))).ToList();

        Assert.Equal(PageRole.Illustration, Suggest(lines));
    }

    [Fact]
    public void Suggest_RecognizesAMapWithOneCaption()
    {
        (int Left, int Top)[] places = [(80, 90), (620, 160), (300, 400), (750, 520), (120, 700), (820, 1000), (90, 1400)];
        var lines = places.Select(place => Line(place.Top, ("River", place.Left, 90))).ToList();
        lines.Add(Line(1450, ("The", 100, 60), ("lands", 170, 100), ("of", 280, 40), ("the", 330, 60), ("north", 400, 100)));

        Assert.Equal(PageRole.Illustration, Suggest(lines));
    }

    [Fact]
    public void Suggest_KeepsAPictureWithAParagraphAsText()
    {
        (int Left, int Top)[] places = [(80, 90), (620, 160), (300, 400), (750, 520), (120, 700), (820, 800)];
        var lines = places.Select(place => Line(place.Top, ("Label", place.Left, 90))).ToList();
        lines.AddRange(Enumerable.Range(0, 5).Select(index => RunningLine(1000 + (index * Pitch))));

        Assert.Equal(PageRole.Text, Suggest(lines));
    }

    [Fact]
    public void Suggest_KeepsACoverWithAFewLargeLinesAsText()
    {
        var lines = new List<OcrLine>
        {
            Line(200, ("THE", 300, 200)),
            Line(350, ("TITLE", 250, 320)),
            Line(900, ("Author", 380, 160)),
            Line(1300, ("A", 100, 30)),
            Line(1350, ("novel", 800, 80)),
        };

        Assert.Equal(PageRole.Text, Suggest(lines));
    }

    private PageRole Suggest(List<OcrLine> lines)
    {
        return _classifier.Suggest(new OcrResult(1000, 1500, lines.Select(line => new OcrBlock(line.Bounds, [line])).ToList()));
    }

    private static int Row(int index)
    {
        return 100 + (index * Pitch);
    }

    /// <summary>A justified line of running text across the text block.</summary>
    private static OcrLine RunningLine(int top)
    {
        return Line(top, ("Some", 100, 90), ("words", 200, 100), ("that", 310, 80), ("run", 400, 60), ("on", 470, 40), ("across", 520, 120), ("the", 650, 60), ("page", 720, 180));
    }

    /// <summary>A line centred on the page with <paramref name="words"/> words of equal width.</summary>
    private static OcrLine Centred(string text, int top, int words)
    {
        var width = words * 110;
        var left = 500 - (width / 2);
        var parts = text.Split(' ');

        return Line(top, [.. parts.Select((part, index) => (part, left + (index * width / parts.Length), (width / parts.Length) - 10))]);
    }

    private static OcrLine Line(int top, params (string Text, int Left, int Width)[] words)
    {
        var ocrWords = words
            .Select(word => new OcrWord(word.Text, new OcrBoundingBox(word.Left, top, word.Width, LineHeight), 0.9))
            .ToList();
        var left = words.Min(word => word.Left);
        var right = words.Max(word => word.Left + word.Width);

        return new OcrLine(string.Join(' ', words.Select(word => word.Text)), new OcrBoundingBox(left, top, right - left, LineHeight), 0.9, ocrWords);
    }
}
