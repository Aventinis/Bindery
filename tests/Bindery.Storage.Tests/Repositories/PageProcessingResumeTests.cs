using Bindery.Core.Models;
using Bindery.Storage.Tests.Infrastructure;

namespace Bindery.Storage.Tests.Repositories;

/// <summary>
/// A whole book through the processing queue, with an app kill in the middle.
/// </summary>
public sealed class PageProcessingResumeTests : IDisposable
{
    private const int CaptureCount = 300;

    private readonly TestStorage _storage = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _storage.Dispose();

    [Fact]
    public async Task AKilledRunResumesWithoutDuplicateOrMissingPages()
    {
        var book = await _storage.Books.CreateAsync("Thick book", Ct);
        var captures = await TestData.AppendCapturesAsync(_storage, book.Id, CaptureCount, Ct);

        foreach (var capture in captures)
        {
            await _storage.Pages.SetPagesForCaptureAsync(capture.Id, [PageSide.Left, PageSide.Right], Ct);
        }

        var completions = new Dictionary<Guid, int>();

        // First run: 250 pages done, then the app dies while two pages are claimed.
        await ProcessAsync(250, completions);
        await _storage.Processing.ClaimNextAsync(book.Id, Ct);
        await _storage.Processing.ClaimNextAsync(book.Id, Ct);

        // Second run after the restart.
        var reset = await _storage.Processing.ResetInterruptedAsync(Ct);
        await ProcessAsync(int.MaxValue, completions);

        var pages = await _storage.Pages.GetByBookAsync(book.Id, Ct);
        Assert.Equal(2, reset);
        Assert.Equal(2 * CaptureCount, pages.Count);
        Assert.All(pages, page => Assert.Equal(PageProcessingState.Completed, page.ProcessingState));
        Assert.Equal(pages.Select(page => page.Id).Order(), completions.Keys.Order());
        Assert.All(completions.Values, count => Assert.Equal(1, count));
        Assert.Equal(new(2 * CaptureCount, 2 * CaptureCount, 0), await _storage.Processing.GetProgressAsync(book.Id, Ct));

        foreach (var page in pages)
        {
            Assert.Equal($"Text of {page.Id}", (await _storage.Texts.GetAsync(page.Id, Ct))?.Text);
        }
    }

    private async Task ProcessAsync(int maxPages, Dictionary<Guid, int> completions)
    {
        for (var processed = 0; processed < maxPages; processed++)
        {
            var page = await _storage.Processing.ClaimNextAsync(null, Ct);

            if (page is null)
            {
                return;
            }

            if (await _storage.Processing.CompleteAsync(page.Id, TestData.Recognition($"Text of {page.Id}", 0.9, TestData.Layout("Recognized")), Ct))
            {
                completions[page.Id] = completions.GetValueOrDefault(page.Id) + 1;
            }
        }
    }
}
