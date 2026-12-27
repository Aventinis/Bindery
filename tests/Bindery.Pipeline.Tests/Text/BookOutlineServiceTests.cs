using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Core.Text;
using Bindery.Pipeline.Tests.Infrastructure;
using Bindery.Pipeline.Text;

namespace Bindery.Pipeline.Tests.Text;

public sealed class BookOutlineServiceTests
{
    private static readonly Guid _bookId = Guid.CreateVersion7();

    private readonly InMemoryBookRepository _books = new();
    private readonly InMemoryChapterRepository _chapters = new();
    private readonly Page _first = Page(PageRole.Text);
    private readonly Page _second = Page(PageRole.Illustration);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task LoadAsync_StoresNewSuggestionsAndReturnsTextPagesAndChapters()
    {
        _books.Add(_bookId, "The Silver Lake");
        var text = new BookText([new TextParagraph(_first.Id, "Chapter 1", TextParagraphKind.Heading, true)], []);
        var suggestion = new ChapterSuggestion(_first.Id, 0, "Chapter 1");
        var suggester = new FixedChapterSuggester(suggestion);
        var service = Service(text, suggester);

        var outline = await service.LoadAsync(_bookId, Token);

        Assert.Same(text, outline.Text);
        Assert.Same(text, suggester.Text);
        Assert.Equal("The Silver Lake", suggester.BookTitle);
        Assert.Equal([suggestion], Assert.Single(_chapters.SuggestionCalls));
        Assert.Equal([_first.Id, _second.Id], outline.PageOrder);
        Assert.Equal((_first.Id, "Chapter 1", ChapterSource.Suggested), (Assert.Single(outline.Chapters).StartPageId, outline.Chapters[0].Title, outline.Chapters[0].Source));
    }

    [Fact]
    public async Task LoadAsync_ThrowsForUnknownBook()
    {
        var service = Service(BookText.Empty, new FixedChapterSuggester());

        await Assert.ThrowsAsync<EntityNotFoundException>(() => service.LoadAsync(_bookId, Token));
        Assert.Empty(_chapters.SuggestionCalls);
    }

    private BookOutlineService Service(BookText text, FixedChapterSuggester suggester)
    {
        return new BookOutlineService(_books, new FixedBookPageRepository([_first, _second]), _chapters, new FixedBookTextService(text), suggester);
    }

    private static Page Page(PageRole role)
    {
        return new Page(Guid.CreateVersion7(), _bookId, Guid.CreateVersion7(), PageSide.Single, PageProcessingState.Completed, null, role);
    }
}
