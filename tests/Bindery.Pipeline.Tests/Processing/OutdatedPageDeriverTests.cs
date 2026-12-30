using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Pipeline.Processing;
using Bindery.Pipeline.Tests.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;

namespace Bindery.Pipeline.Tests.Processing;

public sealed class OutdatedPageDeriverTests
{
    private readonly Guid _bookId = Guid.CreateVersion7();
    private readonly InMemoryPageDerivationRepository _repository = new();
    private readonly InMemoryPageLayoutRepository _layouts = new();
    private readonly FakePageDerivation _derivation = new() { Version = 5, Role = PageRole.Contents };
    private readonly ProcessingSignal _signal = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task DeriveBatchAsync_ReportsNothingToDoWithoutOutdatedPages()
    {
        Assert.False(await Deriver().DeriveBatchAsync(Token));
    }

    [Fact]
    public async Task DeriveBatchAsync_AsksForPagesOlderThanTheCurrentRules()
    {
        await Deriver().DeriveBatchAsync(Token);

        Assert.Equal(5, Assert.Single(_repository.RequestedVersions));
    }

    [Fact]
    public async Task DeriveBatchAsync_DerivesEachPageFromItsStoredLayout()
    {
        var pageId = AddOutdatedPage("Recognized");

        var found = await Deriver().DeriveBatchAsync(Token);

        Assert.True(found);
        var (derived, version) = _repository.Updates[pageId];
        Assert.Equal("Arranged: Recognized", derived.Text);
        Assert.Equal(PageRole.Contents, derived.SuggestedRole);
        Assert.Equal(5, version);
    }

    [Fact]
    public async Task DeriveBatchAsync_TakesAtMostOneBatch()
    {
        for (var index = 0; index < OutdatedPageDeriver.BatchSize + 3; index++)
        {
            AddOutdatedPage($"Page {index}");
        }

        await Deriver().DeriveBatchAsync(Token);

        Assert.Equal(OutdatedPageDeriver.BatchSize, _repository.Updates.Count);
        Assert.Equal(3, _repository.Outdated.Count);
    }

    [Fact]
    public async Task DeriveBatchAsync_MarksAPageWhoseLayoutCannotBeDerived()
    {
        _derivation.FailOnText = "Broken";
        var broken = AddOutdatedPage("Broken");
        var fine = AddOutdatedPage("Fine");

        await Deriver().DeriveBatchAsync(Token);

        Assert.Equal(5, _repository.Marks[broken]);
        Assert.DoesNotContain(broken, _repository.Updates.Keys);
        Assert.Contains(fine, _repository.Updates.Keys);
    }

    [Fact]
    public async Task DeriveBatchAsync_MarksAPageWhoseLayoutIsGone()
    {
        var pageId = Guid.CreateVersion7();
        _repository.Outdated.Add(new OutdatedPage(pageId, _bookId));

        await Deriver().DeriveBatchAsync(Token);

        Assert.Equal(5, _repository.Marks[pageId]);
        Assert.Empty(_derivation.Calls);
    }

    [Fact]
    public async Task DeriveBatchAsync_ReportsProgressOncePerBook()
    {
        var otherBook = Guid.CreateVersion7();
        AddOutdatedPage("First");
        AddOutdatedPage("Second");
        AddOutdatedPage("Third", otherBook);
        var reported = new List<Guid>();
        _signal.ProgressChanged += (_, bookId) => reported.Add(bookId);

        await Deriver().DeriveBatchAsync(Token);

        Assert.Equal([_bookId, otherBook], reported);
    }

    private Guid AddOutdatedPage(string text, Guid? bookId = null)
    {
        var pageId = Guid.CreateVersion7();
        _layouts.Layouts[pageId] = FakeProcessingStep.Result(text);
        _repository.Outdated.Add(new OutdatedPage(pageId, bookId ?? _bookId));

        return pageId;
    }

    private OutdatedPageDeriver Deriver()
    {
        return new OutdatedPageDeriver(_repository, _layouts, _derivation, _signal, NullLogger<OutdatedPageDeriver>.Instance);
    }
}
