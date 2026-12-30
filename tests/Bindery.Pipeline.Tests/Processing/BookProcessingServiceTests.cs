using Bindery.Core.Models;
using Bindery.Core.Processing;
using Bindery.Pipeline.Processing;
using Bindery.Pipeline.Tests.Infrastructure;

namespace Bindery.Pipeline.Tests.Processing;

public sealed class BookProcessingServiceTests : IDisposable
{
    private readonly Guid _bookId = Guid.CreateVersion7();
    private readonly DirectoryBookFileStore _files = new();
    private readonly ProcessingSignal _signal = new();
    private readonly InMemoryCaptureRepository _captures;
    private readonly InMemoryPageRepository _pages;
    private readonly InMemoryPageProcessingRepository _queue;
    private readonly BookProcessingService _service;

    public BookProcessingServiceTests()
    {
        _captures = new InMemoryCaptureRepository(_files);
        _pages = new InMemoryPageRepository(_captures);
        _queue = new InMemoryPageProcessingRepository(_pages, _captures);
        _service = new BookProcessingService(_queue, _signal);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _files.Dispose();
    }

    [Fact]
    public async Task GetProgressAsync_CountsThePagesOfTheBook()
    {
        await AddPagesAsync();
        var claimed = await _queue.ClaimNextAsync(null, Token);
        await _queue.CompleteAsync(claimed!.Id, new PageRecognition("Text", null, FakeProcessingStep.Result("Text"), PageRole.Text, DerivationVersion: 1), Token);

        Assert.Equal(new BookProcessingProgress(2, 1, 0), await _service.GetProgressAsync(_bookId, Token));
    }

    [Fact]
    public async Task RetryFailedAsync_QueuesFailedPagesWakesTheWorkerAndReports()
    {
        await AddPagesAsync();
        var claimed = await _queue.ClaimNextAsync(null, Token);
        await _queue.FailAsync(claimed!.Id, "Broken", Token);
        var reports = new List<Guid>();
        _service.ProgressChanged += (_, bookId) => reports.Add(bookId);

        var retried = await _service.RetryFailedAsync(_bookId, Token);

        Assert.Equal(1, retried);
        Assert.Equal(PageProcessingState.Pending, _queue.StateOf(claimed.Id));
        Assert.Equal([_bookId], reports);
        Assert.True(_signal.WaitAsync(Token).IsCompleted, "The worker was not woken.");
    }

    [Fact]
    public async Task RetryFailedAsync_DoesNothingWithoutFailedPages()
    {
        await AddPagesAsync();

        Assert.Equal(0, await _service.RetryFailedAsync(_bookId, Token));
        Assert.False(_signal.WaitAsync(Token).IsCompleted);
    }

    [Fact]
    public void Prioritize_PrefersTheBookAndWakesTheWorker()
    {
        _service.Prioritize(_bookId);

        Assert.Equal(_bookId, _signal.PreferredBookId);
        Assert.True(_signal.WaitAsync(Token).IsCompleted, "The worker was not woken.");
    }

    [Fact]
    public void ProgressChanged_CanBeUnsubscribed()
    {
        var reports = 0;
        void Count(object? sender, Guid bookId) => reports++;

        _service.ProgressChanged += Count;
        _signal.ReportProgress(_bookId);
        _service.ProgressChanged -= Count;
        _signal.ReportProgress(_bookId);

        Assert.Equal(1, reports);
    }

    private async Task AddPagesAsync()
    {
        using var image = new MemoryStream([0xFF, 0xD8, 0xFF]);
        var capture = await _captures.AppendAsync(_bookId, CaptureMode.DoublePage, image, Token);
        await _pages.SetPagesForCaptureAsync(capture.Id, [PageSide.Left, PageSide.Right], Token);
    }
}
