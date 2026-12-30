using Bindery.Core.Text;
using Bindery.Text.WordCheck;

namespace Bindery.Text.Tests.WordCheck;

public sealed class WordSuggesterTests
{
    private const double Low = 0.6;
    private const double High = 0.95;

    private readonly WordSuggester _suggester = new();

    [Fact]
    public void Suggest_CorrectsARareUncertainWordToAFrequentWordOfTheBook()
    {
        var misread = Page(("Madchen", Low));
        var book = Book(misread, Repeated("Mädchen", 5));

        var result = _suggester.Suggest(book, []);

        var page = Assert.Single(result);
        Assert.Equal(misread.PageId, page.PageId);
        Assert.Equal(new WordSuggestion("Madchen", "Mädchen"), Assert.Single(page.Suggestions));
    }

    [Theory]
    [InlineData("groBe", "große")]
    [InlineData("Narne", "Name")]
    [InlineData("fur", "für")]
    public void Suggest_CorrectsTypicalMisreadings(string word, string expected)
    {
        var book = Book(Page((word, Low)), Repeated(expected, 4));

        var suggestion = Assert.Single(Assert.Single(_suggester.Suggest(book, [])).Suggestions);

        Assert.Equal(expected, suggestion.Suggestion);
    }

    [Fact]
    public void Suggest_KeepsTheCaseOfTheWord()
    {
        // The book mostly writes the word lower case; the misread one starts a sentence.
        var book = Book(Page(("Fur", Low)), Repeated("für", 5));

        Assert.Equal("Für", Assert.Single(Assert.Single(_suggester.Suggest(book, [])).Suggestions).Suggestion);
    }

    [Fact]
    public void Suggest_NothingForAWordRecognizedWithConfidence()
    {
        var book = Book(Page(("Madchen", High)), Repeated("Mädchen", 5));

        Assert.Empty(_suggester.Suggest(book, []));
    }

    [Fact]
    public void Suggest_NothingForAWordWithoutConfidence()
    {
        var book = Book(Page(("Madchen", null)), Repeated("Mädchen", 5));

        Assert.Empty(_suggester.Suggest(book, []));
    }

    [Fact]
    public void Suggest_NothingForAWordThatRecursInTheBook()
    {
        // "Mutter" and "Mütter" are both words: a word the book uses often is spelled right.
        var book = Book(Page(("Mutter", Low)), Repeated("Mutter", 3), Repeated("Mütter", 30));

        Assert.Empty(_suggester.Suggest(book, []));
    }

    [Fact]
    public void Suggest_NothingWhenTheOtherWordIsRareToo()
    {
        var book = Book(Page(("Madchen", Low)), Repeated("Mädchen", 2));

        Assert.Empty(_suggester.Suggest(book, []));
    }

    [Fact]
    public void Suggest_NothingWhenTheOtherWordIsNotFarMoreFrequent()
    {
        var book = Book(Page(("Brüder", Low), ("Brüder", Low)), Repeated("Bruder", 5));

        Assert.Empty(_suggester.Suggest(book, []));
    }

    [Fact]
    public void Suggest_TakesTheMostFrequentCorrection()
    {
        var book = Book(Page(("Hanse", Low)), Repeated("Hänse", 4), Repeated("Hause", 9));

        Assert.Equal("Hause", Assert.Single(Assert.Single(_suggester.Suggest(book, [])).Suggestions).Suggestion);
    }

    [Fact]
    public void Suggest_SuggestsAWordOncePerPage()
    {
        var book = Book(Page(("Madchen", Low), ("und", High), ("Madchen", Low)), Repeated("Mädchen", 9));

        Assert.Single(Assert.Single(_suggester.Suggest(book, [])).Suggestions);
    }

    [Fact]
    public void Suggest_NothingOnAPageTheUserChecked()
    {
        var checkedPage = Page(("Madchen", Low)) with { IsChecked = true };

        Assert.Empty(_suggester.Suggest(Book(checkedPage, Repeated("Mädchen", 5)), []));
    }

    [Fact]
    public void Suggest_CountsTheWordsOfCheckedPages()
    {
        var corrected = Repeated("Mädchen", 5) with { IsChecked = true };

        Assert.Single(_suggester.Suggest(Book(Page(("Madchen", Low)), corrected), []));
    }

    [Fact]
    public void Suggest_NothingForAWordTheUserKept()
    {
        var book = Book(Page(("Madchen", Low)), Repeated("Mädchen", 5));

        Assert.Empty(_suggester.Suggest(book, ["madchen"]));
    }

    [Theory]
    [InlineData("1")]
    [InlineData("l")]
    [InlineData("A1")]
    public void Suggest_NothingForNumbersAndSingleLetters(string word)
    {
        var book = Book(Page((word, Low)), Repeated("I", 20), Repeated("Al", 20), Repeated("11", 20));

        Assert.Empty(_suggester.Suggest(book, []));
    }

    [Fact]
    public void Suggest_ListsPagesInTheOrderGiven()
    {
        var first = Page(("fur", Low));
        var second = Page(("Madchen", Low));
        var book = Book(first, Repeated("für", 5), second, Repeated("Mädchen", 5));

        Assert.Equal([first.PageId, second.PageId], _suggester.Suggest(book, []).Select(page => page.PageId));
    }

    [Fact]
    public void Suggest_NothingForAnEmptyBook()
    {
        Assert.Empty(_suggester.Suggest([], []));
    }

    private static IReadOnlyList<PageWords> Book(params PageWords[] pages)
    {
        return pages;
    }

    private static PageWords Page(params (string Text, double? Confidence)[] words)
    {
        var recognized = words.Select(word => new RecognizedWord(word.Text, word.Confidence)).ToList();

        return new PageWords(Guid.CreateVersion7(), recognized, IsChecked: false);
    }

    private static PageWords Repeated(string word, int count)
    {
        var words = Enumerable.Repeat(new RecognizedWord(word, High), count).ToList();

        return new PageWords(Guid.CreateVersion7(), words, IsChecked: false);
    }
}
