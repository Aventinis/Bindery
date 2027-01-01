using Bindery.Text.Chapters;

namespace Bindery.Text.Tests.Chapters;

public sealed class ChapterHeadingPatternTests
{
    [Theory]
    [InlineData("Kapitel 3")]
    [InlineData("KAPITEL 12")]
    [InlineData("Kapitel 3.")]
    [InlineData("Kapitel XII")]
    [InlineData("Kapitel iv")]
    [InlineData("Kapitel 3: Die Reise")]
    [InlineData("Kapitel 3 – Die Reise")]
    [InlineData("Kapitel eins")]
    [InlineData("Kapitel Einundzwanzig")]
    [InlineData("Chapter 7")]
    [InlineData("CHAPTER TWENTY-ONE")]
    [InlineData("Chapter Seven The Storm")]
    [InlineData("Part One")]
    [InlineData("Teil 2")]
    [InlineData("Buch III")]
    [InlineData("Erstes Kapitel")]
    [InlineData("Zweiter Teil")]
    [InlineData("Drittes Buch: Der Winter")]
    [InlineData("First Chapter")]
    [InlineData("Prolog")]
    [InlineData("PROLOGUE")]
    [InlineData("Epilog: Zehn Jahre später")]
    [InlineData("Vorwort")]
    [InlineData("Nachwort des Herausgebers")]
    [InlineData("Introduction")]
    public void IsChapterHeading_AcceptsHeadings(string text)
    {
        Assert.True(ChapterHeadingPattern.IsChapterHeading(text));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Kapitel")]
    [InlineData("Chapter and verse")]
    [InlineData("Kapitel 3 beschreibt, wie alles begann.")]
    [InlineData("Part of the reason was the weather.")]
    [InlineData("Teil vorbei")]
    [InlineData("Buchhandlung 3")]
    [InlineData("Book of Days")]
    [InlineData("Prologe")]
    [InlineData("Im Vorwort steht es")]
    [InlineData("Einleitung und Schluss waren kurz, aber der Rest des Buches war sehr lang geraten")]
    [InlineData("Anna las das dritte Kapitel")]
    [InlineData("BOOK ONE OF")]
    [InlineData("Book One of the Northern Trilogy")]
    [InlineData("Band 2 der Reihe")]
    [InlineData("Teil 3 einer Reihe")]
    public void IsChapterHeading_RejectsRunningTextAndOtherWords(string text)
    {
        Assert.False(ChapterHeadingPattern.IsChapterHeading(text));
    }

    [Theory]
    [InlineData("Part One")]
    [InlineData("PART TWO")]
    [InlineData("Part 3: The Return")]
    [InlineData("Teil 2")]
    [InlineData("Zweiter Teil")]
    [InlineData("Erster Teil – Die Stadt")]
    [InlineData("Buch III")]
    [InlineData("Drittes Buch: Der Winter")]
    [InlineData("Book Two")]
    [InlineData("Second Book")]
    [InlineData("Last Part")]
    public void IsPartHeading_AcceptsNumberedPartsOfTheBook(string text)
    {
        Assert.True(ChapterHeadingPattern.IsPartHeading(text));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Chapter 7")]
    [InlineData("Kapitel 3: Die Reise")]
    [InlineData("Erstes Kapitel")]
    [InlineData("Act II")]
    [InlineData("Section 4")]
    [InlineData("Abschnitt 2")]
    [InlineData("Prologue")]
    [InlineData("3")]
    [InlineData("Part of the reason was the weather.")]
    [InlineData("Book One of the Northern Trilogy")]
    [InlineData("Teil 3 einer Reihe")]
    [InlineData("Partridge 2")]
    [InlineData("Teilung 3")]
    public void IsPartHeading_RejectsChaptersAndRunningText(string text)
    {
        Assert.False(ChapterHeadingPattern.IsPartHeading(text));
    }

    [Theory]
    [InlineData("3")]
    [InlineData("12.")]
    [InlineData("XII")]
    [InlineData("iv")]
    [InlineData("– 7 –")]
    public void IsNumber_AcceptsChapterNumbers(string text)
    {
        Assert.True(ChapterHeadingPattern.IsNumber(text));
    }

    [Theory]
    [InlineData("")]
    [InlineData("1234")]
    [InlineData("Civil")]
    [InlineData("3 Tage")]
    [InlineData("* * *")]
    public void IsNumber_RejectsOtherText(string text)
    {
        Assert.False(ChapterHeadingPattern.IsNumber(text));
    }
}
