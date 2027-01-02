using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Core.Processing;
using Bindery.Core.Storage;
using Bindery.Core.Text;
using Bindery.Pipeline.Processing;
using Bindery.Pipeline.Splitting;
using Bindery.Pipeline.Tests.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;

namespace Bindery.Pipeline.Tests.Processing;

public sealed class PageProcessingWorkerTests : IDisposable
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(10);

    private readonly Guid _bookId = Guid.CreateVersion7();
    private readonly DirectoryBookFileStore _files = new();
    private readonly InMemoryCaptureSplitRepository _splits = new();
    private readonly FakeGutterDetector _detector = new();
    private readonly FakeProcessingStep _step = new();
    private readonly RecordingOutdatedPageDeriver _deriver = new();
    private readonly RecordingOutdatedPictureFinder _pictures = new();
    private readonly ProcessingSignal _signal = new();
    private readonly ImmediateTimeProvider _clock = new();
    private readonly InMemoryCaptureRepository _captures;
    private readonly InMemoryPageRepository _pages;
    private readonly InMemoryPageProcessingRepository _queue;
    private readonly PageSplitService _splitter;
    private readonly PageProcessingOptions _options;

    public PageProcessingWorkerTests()
    {
        _captures = new InMemoryCaptureRepository(_files);
        _pages = new InMemoryPageRepository(_captures);
        _queue = new InMemoryPageProcessingRepository(_pages, _captures);
        _splitter = new PageSplitService(_captures, _splits, _pages, _files, _detector, _signal, TimeProvider.System, NullLogger<PageSplitService>.Instance);
        _options = new PageProcessingOptions(Path.Combine(_files.Root, "work"));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _files.Dispose();
    }

    [Fact]
    public async Task RunAsync_ProcessesAllPagesInReadingOrder()
    {
        var first = await AddCaptureWithPagesAsync(CaptureMode.DoublePage);
        var second = await AddCaptureWithPagesAsync(CaptureMode.SinglePage);

        await RunUntilAsync(AllCompleted);

        Assert.Equal([first[0].Id, first[1].Id, second[0].Id], _step.Pages);
        Assert.All(_pages.Snapshot(), page => Assert.Equal($"Text of {page.Id}", _queue.Texts[page.Id].Text));
        Assert.All(_pages.Snapshot(), page => Assert.Equal(0.8, _queue.Texts[page.Id].Confidence));
    }

    [Fact]
    public async Task RunAsync_StoresTheArrangedTextAndTheLayout()
    {
        _step.Behavior = (context, _) =>
        {
            context.Derived = new DerivedPage("Arranged text", 0.9, PageRole.Text);

            return Task.CompletedTask;
        };
        await AddCaptureWithPagesAsync(CaptureMode.SinglePage);

        await RunUntilAsync(AllCompleted);

        var page = Assert.Single(_pages.Snapshot());
        Assert.Equal("Arranged text", _queue.Texts[page.Id].Text);
        Assert.Equal(0.9, _queue.Texts[page.Id].Confidence);
        Assert.Equal($"Text of {page.Id}", _queue.Layouts[page.Id].Text);
    }

    [Fact]
    public async Task RunAsync_StoresTheVersionOfTheDerivation()
    {
        _step.Behavior = (context, _) =>
        {
            context.Derived = new DerivedPage("Arranged text", 0.9, PageRole.Text);
            context.DerivationVersion = 4;

            return Task.CompletedTask;
        };
        await AddCaptureWithPagesAsync(CaptureMode.SinglePage);

        await RunUntilAsync(AllCompleted);

        Assert.Equal(4, _queue.DerivationVersions[Assert.Single(_pages.Snapshot()).Id]);
    }

    [Fact]
    public async Task RunAsync_WithoutDerivationStoresTheEngineTextAsVersionZero()
    {
        await AddCaptureWithPagesAsync(CaptureMode.SinglePage);

        await RunUntilAsync(AllCompleted);

        var page = Assert.Single(_pages.Snapshot());
        Assert.Equal($"Text of {page.Id}", _queue.Texts[page.Id].Text);
        Assert.Equal(0, _queue.DerivationVersions[page.Id]);
        Assert.Equal(PageRole.Text, page.Role);
    }

    [Fact]
    public async Task RunAsync_DerivesOutdatedPagesWhenNothingWaitsForRecognition()
    {
        _deriver.Batches = 2;

        await RunUntilAsync(() => _deriver.Calls >= 3);

        Assert.Equal(3, _deriver.Calls);
    }

    [Fact]
    public async Task RunAsync_SearchesOutdatedPicturesOnceNothingIsLeftToDerive()
    {
        _deriver.Batches = 1;
        _pictures.Batches = 2;

        await RunUntilAsync(() => _pictures.Calls >= 3);

        Assert.Equal(3, _pictures.Calls);
        Assert.True(_deriver.Calls >= 4);
    }

    [Fact]
    public async Task RunAsync_StoresThePicturesTheStepsFound()
    {
        PictureRegion[] found = [new(0.1, 0.2, 0.8, 0.3)];
        _step.Behavior = (context, _) =>
        {
            context.Pictures = found;
            context.PictureVersion = 3;

            return Task.CompletedTask;
        };
        await AddCaptureWithPagesAsync(CaptureMode.SinglePage);

        await RunUntilAsync(AllCompleted);

        var stored = _queue.Pictures[Assert.Single(_pages.Snapshot()).Id];
        Assert.Equal(found, stored.Regions);
        Assert.Equal(3, stored.Version);
    }

    [Fact]
    public async Task RunAsync_RecognizesWaitingPagesBeforeDerivingOutdatedOnes()
    {
        var pendingAtFirstBatch = -1;
        _deriver.OnBatch = () =>
        {
            if (pendingAtFirstBatch < 0)
            {
                pendingAtFirstBatch = _pages.Snapshot().Count(page => page.ProcessingState != PageProcessingState.Completed);
            }
        };
        await AddCaptureWithPagesAsync(CaptureMode.DoublePage);

        await RunUntilAsync(() => AllCompleted() && _deriver.Calls > 0);

        Assert.Equal(0, pendingAtFirstBatch);
    }

    [Fact]
    public async Task RunAsync_StoresTheSuggestedRole()
    {
        _step.Behavior = (context, _) =>
        {
            context.Derived = new DerivedPage("Text", 0.9, PageRole.Illustration);

            return Task.CompletedTask;
        };
        await AddCaptureWithPagesAsync(CaptureMode.SinglePage);

        await RunUntilAsync(AllCompleted);

        var page = Assert.Single(_pages.Snapshot());
        Assert.Equal(PageRole.Illustration, page.Role);
        Assert.Equal(PageRoleSource.Suggested, page.RoleSource);
    }

    [Fact]
    public async Task RunAsync_KeepsTheRoleTheUserChose()
    {
        _step.Behavior = (context, _) =>
        {
            context.Derived = new DerivedPage("Text", 0.9, PageRole.Illustration);

            return Task.CompletedTask;
        };
        await AddCaptureWithPagesAsync(CaptureMode.SinglePage);
        await _pages.SetRoleAsync(Assert.Single(_pages.Snapshot()).Id, PageRole.Skip, Token);

        await RunUntilAsync(AllCompleted);

        var page = Assert.Single(_pages.Snapshot());
        Assert.Equal(PageRole.Skip, page.Role);
        Assert.Equal(PageRoleSource.User, page.RoleSource);
    }

    [Fact]
    public async Task RunAsync_SplitsCapturesWithoutPagesBeforeProcessing()
    {
        await AddCaptureAsync(CaptureMode.DoublePage);

        await RunUntilAsync(() => _pages.Snapshot().Count == 2 && AllCompleted());

        Assert.Single(_detector.AnalysedImages);
        Assert.Equal(2, _step.Pages.Count);
    }

    [Fact]
    public async Task RunAsync_RecognizesBeforeEveryCaptureIsSplit()
    {
        for (var index = 0; index < 12; index++)
        {
            await AddCaptureAsync(CaptureMode.SinglePage);
        }

        var unsplitAtFirstPage = -1;
        _step.Behavior = async (_, cancellationToken) =>
        {
            if (unsplitAtFirstPage < 0)
            {
                unsplitAtFirstPage = (await _queue.GetCapturesWithoutPagesAsync(cancellationToken)).Count;
            }
        };

        await RunUntilAsync(() => _pages.Snapshot().Count == 12 && AllCompleted());

        Assert.Equal(7, unsplitAtFirstPage);
    }

    [Fact]
    public async Task RunAsync_MarksAFailedPageAndGoesOn()
    {
        var pages = await AddCaptureWithPagesAsync(CaptureMode.DoublePage);
        _step.Behavior = FailFor(pages[0].Id, new InvalidDataException("unreadable"));

        await RunUntilAsync(() => _queue.StateOf(pages[1].Id) == PageProcessingState.Completed);

        var failed = _pages.Snapshot().Single(page => page.Id == pages[0].Id);
        Assert.Equal(PageProcessingState.Failed, failed.ProcessingState);
        Assert.Equal("InvalidDataException: unreadable", failed.ProcessingError);
        Assert.False(_queue.Texts.ContainsKey(pages[0].Id));
    }

    [Fact]
    public async Task RunAsync_SkipsAPageThatWasDeletedMeanwhile()
    {
        var pages = await AddCaptureWithPagesAsync(CaptureMode.DoublePage);
        _step.Behavior = FailFor(pages[0].Id, new EntityNotFoundException(nameof(Page), pages[0].Id));

        await RunUntilAsync(() => _queue.StateOf(pages[1].Id) == PageProcessingState.Completed);

        Assert.Equal(PageProcessingState.Processing, _queue.StateOf(pages[0].Id));
    }

    [Fact]
    public async Task RunAsync_LeavesAnInterruptedPageForTheNextStart()
    {
        var pages = await AddCaptureWithPagesAsync(CaptureMode.SinglePage);
        var entered = new TaskCompletionSource();
        _step.Behavior = (_, cancellationToken) => BlockAsync(entered, cancellationToken);

        using (var stop = CancellationTokenSource.CreateLinkedTokenSource(Token))
        {
            var run = CreateWorker().RunAsync(stop.Token);
            await entered.Task.WaitAsync(_timeout, Token);
            await stop.CancelAsync();
            await run.WaitAsync(_timeout, Token);
        }

        Assert.Equal(PageProcessingState.Processing, _queue.StateOf(pages[0].Id));

        _step.Behavior = null;
        await RunUntilAsync(AllCompleted);

        Assert.Equal([pages[0].Id, pages[0].Id], _step.Pages);
    }

    [Fact]
    public async Task RunAsync_WakesUpForNewWork()
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(Token);
        var run = CreateWorker().RunAsync(stop.Token);

        // Give the worker time to find nothing and start waiting.
        await Task.Delay(100, Token);
        var pages = await AddCaptureWithPagesAsync(CaptureMode.SinglePage);
        _signal.Wake();

        await WaitUntilAsync(AllCompleted);
        await stop.CancelAsync();
        await run.WaitAsync(_timeout, Token);

        Assert.Equal([pages[0].Id], _step.Pages);
    }

    [Fact]
    public async Task RunAsync_ProcessesThePreferredBookFirst()
    {
        await AddCaptureWithPagesAsync(CaptureMode.SinglePage);
        var otherBook = Guid.CreateVersion7();
        var preferred = await AddCaptureWithPagesAsync(CaptureMode.SinglePage, otherBook);
        _signal.Prefer(otherBook);

        await RunUntilAsync(AllCompleted);

        Assert.Equal(preferred[0].Id, _step.Pages[0]);
    }

    [Fact]
    public async Task RunAsync_DeletesTheWorkFileAfterEveryPage()
    {
        await AddCaptureWithPagesAsync(CaptureMode.DoublePage);

        await RunUntilAsync(AllCompleted);

        Assert.All(_step.WorkFiles, path => Assert.Equal(_options.WorkFilePath, path));
        Assert.False(File.Exists(_options.WorkFilePath));
    }

    [Fact]
    public async Task RunAsync_ReportsProgressOfTheBook()
    {
        await AddCaptureWithPagesAsync(CaptureMode.DoublePage);
        var reports = new List<Guid>();
        _signal.ProgressChanged += (_, bookId) =>
        {
            lock (reports)
            {
                reports.Add(bookId);
            }
        };

        await RunUntilAsync(AllCompleted);

        lock (reports)
        {
            Assert.Equal([_bookId, _bookId], reports);
        }
    }

    [Fact]
    public async Task RunAsync_TriesAgainAfterAnUnexpectedError()
    {
        await AddCaptureWithPagesAsync(CaptureMode.SinglePage);
        _queue.ClaimFailure = new InvalidOperationException("database is locked");

        await RunUntilAsync(AllCompleted);

        Assert.Equal(1, _clock.TimersCreated);
    }

    [Fact]
    public async Task RunAsync_WorksFromTheFirstWaitingPageUntilNoneIsLeft()
    {
        await AddCaptureWithPagesAsync(CaptureMode.DoublePage);
        await AddCaptureWithPagesAsync(CaptureMode.SinglePage, Guid.CreateVersion7());
        var workingDuringSteps = new List<bool>();
        _step.Behavior = (_, _) =>
        {
            workingDuringSteps.Add(_signal.IsWorking);

            return Task.CompletedTask;
        };
        var changes = RecordWorkingChanges();

        await RunUntilAsync(() => AllCompleted() && changes.Count == 2);

        Assert.Equal([true, true, true], workingDuringSteps);
        Assert.Equal([true, false], changes);
    }

    [Fact]
    public async Task RunAsync_WorksWhileSplittingCaptures()
    {
        await AddCaptureAsync(CaptureMode.DoublePage);
        var changes = RecordWorkingChanges();

        await RunUntilAsync(() => AllCompleted() && changes.Count == 2);

        Assert.Equal([true, false], changes);
    }

    [Fact]
    public async Task RunAsync_DoesNotCountUpdatingOutdatedPagesAsWorking()
    {
        _deriver.Batches = 2;
        _pictures.Batches = 2;
        var changes = RecordWorkingChanges();

        await RunUntilAsync(() => _pictures.Calls >= 3);

        Assert.Empty(changes);
        Assert.False(_signal.IsWorking);
    }

    [Fact]
    public async Task RunAsync_StopsWorkingWhenItIsStopped()
    {
        await AddCaptureWithPagesAsync(CaptureMode.SinglePage);
        var entered = new TaskCompletionSource();
        _step.Behavior = (_, cancellationToken) => BlockAsync(entered, cancellationToken);
        var changes = RecordWorkingChanges();

        using (var stop = CancellationTokenSource.CreateLinkedTokenSource(Token))
        {
            var run = CreateWorker().RunAsync(stop.Token);
            await entered.Task.WaitAsync(_timeout, Token);
            Assert.True(_signal.IsWorking);
            await stop.CancelAsync();
            await run.WaitAsync(_timeout, Token);
        }

        Assert.False(_signal.IsWorking);
        Assert.Equal([true, false], changes);
    }

    private static async Task BlockAsync(TaskCompletionSource entered, CancellationToken cancellationToken)
    {
        entered.TrySetResult();
        await Task.Delay(Timeout.Infinite, cancellationToken);
    }

    private static Func<PageProcessingContext, CancellationToken, Task> FailFor(Guid pageId, Exception exception)
    {
        return (context, _) => context.Page.Id == pageId ? Task.FromException(exception) : Task.CompletedTask;
    }

    /// <summary>Records the value of <see cref="ProcessingSignal.IsWorking"/> after every change.</summary>
    private List<bool> RecordWorkingChanges()
    {
        var changes = new List<bool>();
        _signal.WorkingChanged += (_, _) =>
        {
            lock (changes)
            {
                changes.Add(_signal.IsWorking);
            }
        };

        return changes;
    }

    private bool AllCompleted()
    {
        var pages = _pages.Snapshot();

        return pages.Count > 0 && pages.All(page => page.ProcessingState == PageProcessingState.Completed);
    }

    private PageProcessingWorker CreateWorker()
    {
        return new PageProcessingWorker(
            _queue,
            _splitter,
            [_step],
            _deriver,
            _pictures,
            _signal,
            _options,
            _clock,
            NullLogger<PageProcessingWorker>.Instance);
    }

    private async Task RunUntilAsync(Func<bool> condition)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(Token);
        var run = CreateWorker().RunAsync(stop.Token);

        await WaitUntilAsync(condition);
        await stop.CancelAsync();
        await run.WaitAsync(_timeout, Token);
    }

    private async Task WaitUntilAsync(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow + _timeout;

        while (!condition())
        {
            Assert.True(DateTime.UtcNow < deadline, "The worker did not get there in time.");
            await Task.Delay(10, Token);
        }
    }

    private async Task<ScanCapture> AddCaptureAsync(CaptureMode mode, Guid? bookId = null)
    {
        using var image = new MemoryStream([0xFF, 0xD8, 0xFF]);

        return await _captures.AppendAsync(bookId ?? _bookId, mode, image, Token);
    }

    private async Task<IReadOnlyList<Page>> AddCaptureWithPagesAsync(CaptureMode mode, Guid? bookId = null)
    {
        var capture = await AddCaptureAsync(mode, bookId);
        PageSide[] sides = mode == CaptureMode.DoublePage ? [PageSide.Left, PageSide.Right] : [PageSide.Single];

        return await _pages.SetPagesForCaptureAsync(capture.Id, sides, Token);
    }
}
