using System.Collections.ObjectModel;
using Bindery.App.Features.Shared;
using Bindery.App.Resources.Strings;
using Bindery.Core.Models;
using Bindery.Core.Processing;
using Bindery.Core.Scanning;
using Bindery.Core.Splitting;
using Bindery.Core.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Page = Bindery.Core.Models.Page;

namespace Bindery.App.Features.Pages;

/// <summary>
/// State of the page overview: all captures of a book in reading order, which can be reordered, retaken,
/// switched between double and single page, or deleted, and how far their text recognition is.
/// </summary>
public sealed partial class PagesViewModel(
    ICaptureService captureService,
    IPageSplitService splitService,
    ICaptureRepository captureRepository,
    IBookRepository bookRepository,
    IPageRepository pageRepository,
    IPageTextRepository textRepository,
    IBookProcessingService processing,
    ILogger<PagesViewModel> logger) : ObservableObject, IQueryAttributable
{
    /// <summary>Query parameter carrying the id of the book.</summary>
    public const string BookIdParameter = "bookId";

    public ObservableCollection<PageGridItem> Items { get; } = [];

    public Guid BookId { get; private set; }

    [ObservableProperty]
    public partial string BookTitle { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string CounterText { get; private set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string? ErrorMessage { get; private set; }

    public bool HasError => ErrorMessage is not null;

    /// <summary>A short confirmation of the last change, e.g. that the cover was set.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasInfo))]
    public partial string? InfoMessage { get; private set; }

    public bool HasInfo => InfoMessage is not null;

    [ObservableProperty]
    public partial string ProcessingText { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool HasFailedPages { get; private set; }

    /// <summary>How many pages are left out of the book text (illustrations, contents, skipped pages).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasExcludedPages))]
    public partial string? ExcludedText { get; private set; }

    public bool HasExcludedPages => ExcludedText is not null;

    /// <summary>How many pages of the book text have uncertain recognized text.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasUncertainPages))]
    public partial string? UncertainText { get; private set; }

    public bool HasUncertainPages => UncertainText is not null;

    /// <summary>The first page of the book text with uncertain text, where the review starts.</summary>
    public Guid? FirstUncertainPageId { get; private set; }

    /// <summary>Follows the processing progress of the book until <see cref="StopWatching"/>.</summary>
    public void StartWatching()
    {
        processing.ProgressChanged += OnProgressChanged;
    }

    public void StopWatching()
    {
        processing.ProgressChanged -= OnProgressChanged;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(BookIdParameter, out var value) && Guid.TryParse(value?.ToString(), out var bookId))
        {
            BookId = bookId;
        }
    }

    /// <summary>
    /// Loads the captures, then creates missing previews one by one and splits captures that have no pages
    /// yet (e.g. because the app was closed right after taking them).
    /// </summary>
    [RelayCommand]
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            var book = await bookRepository.GetAsync(BookId, cancellationToken);
            BookTitle = book?.Title ?? string.Empty;

            processing.Prioritize(BookId);

            var captures = await captureService.GetCapturesAsync(BookId, cancellationToken);
            ShowCaptures(captures);
            await UpdateProcessingAsync(cancellationToken);
            await CreateMissingThumbnailsAsync(cancellationToken);
            await SplitCapturesAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Loading the page overview failed.");
        }
    }

    [RelayCommand]
    private async Task RetryFailedAsync(CancellationToken cancellationToken)
    {
        await RunAsync(RetryFailedPagesAsync, cancellationToken);
        await UpdateProcessingGuardedAsync();
    }

    /// <summary>Stores the order of <see cref="Items"/> after the user dragged a capture to a new place.</summary>
    [RelayCommand]
    private async Task SaveOrderAsync(CancellationToken cancellationToken)
    {
        await RunAsync(SaveCurrentOrderAsync, cancellationToken);
        Renumber();
    }

    public Task ToggleModeAsync(PageGridItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        var mode = item.Capture.Mode == CaptureMode.DoublePage ? CaptureMode.SinglePage : CaptureMode.DoublePage;

        return RunAndReloadAsync(cancellationToken => captureService.SetModeAsync(item.Capture.Id, mode, cancellationToken));
    }

    public Task DeleteAsync(PageGridItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        return RunAndReloadAsync(cancellationToken => captureRepository.DeleteAsync(item.Capture.Id, cancellationToken));
    }

    /// <summary>
    /// Sets the role the user chose for one side of a capture, or for all its pages if <paramref name="side"/>
    /// is <see langword="null"/>.
    /// </summary>
    public async Task SetRoleAsync(PageGridItem item, PageSide? side, PageRole role)
    {
        ArgumentNullException.ThrowIfNull(item);

        await RunAsync(cancellationToken => SetRoleOfPagesAsync(item.Capture.Id, side, role, cancellationToken), CancellationToken.None);
        await UpdateProcessingGuardedAsync();
    }

    /// <summary>
    /// Returns the page on <paramref name="side"/> of a capture (the first one if that side does not exist), or
    /// <see langword="null"/> if the capture has no pages yet.
    /// </summary>
    public async Task<Guid?> FindPageAsync(PageGridItem item, PageSide side)
    {
        ArgumentNullException.ThrowIfNull(item);

        try
        {
            var pages = await pageRepository.GetByCaptureAsync(item.Capture.Id, CancellationToken.None);
            var page = pages.FirstOrDefault(page => page.Side == side) ?? pages.FirstOrDefault();

            if (page is null)
            {
                ErrorMessage = AppResources.PagesRoleNotReady;
            }

            return page?.Id;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Finding the page of capture {CaptureId} failed.", item.Capture.Id);
            ErrorMessage = AppResources.PagesChangeFailed;

            return null;
        }
    }

    /// <summary>Makes the page on <paramref name="side"/> of a capture the book's cover.</summary>
    public Task SetCoverAsync(PageGridItem item, PageSide side)
    {
        ArgumentNullException.ThrowIfNull(item);

        return RunAsync(cancellationToken => SetCoverPageAsync(item.Capture.Id, side, cancellationToken), CancellationToken.None);
    }

    private async Task SetCoverPageAsync(Guid captureId, PageSide side, CancellationToken cancellationToken)
    {
        var pages = await pageRepository.GetByCaptureAsync(captureId, cancellationToken);
        var cover = pages.FirstOrDefault(page => page.Side == side) ?? pages.FirstOrDefault();

        if (cover is null || await bookRepository.GetAsync(BookId, cancellationToken) is not { } book)
        {
            ErrorMessage = AppResources.PagesRoleNotReady;
            return;
        }

        await bookRepository.UpdateAsync(book with { CoverPageId = cover.Id }, cancellationToken);
        InfoMessage = AppResources.PagesCoverSet;
    }

    private async Task SetRoleOfPagesAsync(Guid captureId, PageSide? side, PageRole role, CancellationToken cancellationToken)
    {
        var pages = await pageRepository.GetByCaptureAsync(captureId, cancellationToken);
        var chosen = pages.Where(page => side is null || page.Side == side).ToList();

        if (chosen.Count == 0)
        {
            ErrorMessage = AppResources.PagesRoleNotReady;
            return;
        }

        foreach (var page in chosen)
        {
            await pageRepository.SetRoleAsync(page.Id, role, cancellationToken);
        }
    }

    private async Task RetryFailedPagesAsync(CancellationToken cancellationToken)
    {
        await processing.RetryFailedAsync(BookId, cancellationToken);
    }

    /// <summary>
    /// Shows the progress of text recognition, the pages left out of the book text and those with uncertain text,
    /// and marks captures with failed pages, pages that are not text or uncertain text.
    /// </summary>
    private async Task UpdateProcessingAsync(CancellationToken cancellationToken)
    {
        var progress = await processing.GetProgressAsync(BookId, cancellationToken);
        var pages = await pageRepository.GetByBookAsync(BookId, cancellationToken);
        var statuses = (await textRepository.GetStatusesByBookAsync(BookId, cancellationToken)).ToDictionary(status => status.PageId);
        var pagesByCapture = pages.ToLookup(page => page.CaptureId);
        var excluded = pages.Count(page => !page.Role.IsBookText());

        ProcessingText = ProcessingStatusText.Count(progress);
        HasFailedPages = progress.Failed > 0;
        ExcludedText = excluded switch
        {
            0 => null,
            1 => AppResources.PagesExcludedOne,
            _ => string.Format(AppResources.Culture, AppResources.PagesExcludedFormat, excluded),
        };

        ShowUncertainPages(pages, statuses);

        foreach (var item in Items)
        {
            var pagesOfCapture = pagesByCapture[item.Capture.Id].ToList();
            item.HasFailedPage = pagesOfCapture.Any(page => page.ProcessingState == PageProcessingState.Failed);
            item.RoleBadge = PageRoleNames.Badge(pagesOfCapture);
            item.NeedsTextReview = pagesOfCapture.Any(page => IsUncertain(page, statuses));
            item.HasEditedText = pagesOfCapture.Any(page => statuses.GetValueOrDefault(page.Id)?.Source == PageTextSource.UserEdited);
        }
    }

    private void ShowUncertainPages(IReadOnlyList<Page> pages, Dictionary<Guid, PageTextStatus> statuses)
    {
        var uncertain = pages.Where(page => IsUncertain(page, statuses)).ToList();

        FirstUncertainPageId = uncertain.FirstOrDefault()?.Id;
        UncertainText = uncertain.Count switch
        {
            0 => null,
            1 => AppResources.PagesUncertainOne,
            _ => string.Format(AppResources.Culture, AppResources.PagesUncertainFormat, uncertain.Count),
        };
    }

    /// <summary>Whether a page of the book text has uncertain recognized text.</summary>
    private static bool IsUncertain(Page page, Dictionary<Guid, PageTextStatus> statuses)
    {
        return page.Role.IsBookText() && statuses.TryGetValue(page.Id, out var status) && status.IsUncertain;
    }

    private async Task UpdateProcessingGuardedAsync()
    {
        try
        {
            await UpdateProcessingAsync(CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Updating the processing progress failed.");
        }
    }

    private void OnProgressChanged(object? sender, Guid bookId)
    {
        if (bookId == BookId)
        {
            MainThread.BeginInvokeOnMainThread(RefreshProgress);
        }
    }

    private async void RefreshProgress()
    {
        await UpdateProcessingGuardedAsync();
    }

    private async Task SaveCurrentOrderAsync(CancellationToken cancellationToken)
    {
        var order = Items.Select(item => item.Capture.Id).ToList();
        await captureRepository.ReorderAsync(BookId, order, cancellationToken);
    }

    private async Task RunAndReloadAsync(Func<CancellationToken, Task> operation)
    {
        await RunAsync(operation, CancellationToken.None);

        // Stop creating previews for the old list before loading the new one.
        LoadCommand.Cancel();
        await LoadCommand.ExecuteAsync(null);
    }

    private async Task RunAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken)
    {
        ErrorMessage = null;
        InfoMessage = null;

        try
        {
            await operation(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Changing the captures failed.");
            ErrorMessage = AppResources.PagesChangeFailed;
        }
    }

    private void ShowCaptures(IReadOnlyList<CaptureThumbnail> captures)
    {
        Items.Clear();

        foreach (var capture in captures)
        {
            Items.Add(new PageGridItem(capture.Capture, capture.ThumbnailPath));
        }

        var pages = captures.Sum(capture => capture.Capture.Mode == CaptureMode.DoublePage ? 2 : 1);
        CounterText = string.Format(AppResources.Culture, AppResources.ScanCounterFormat, captures.Count, pages);
    }

    private async Task CreateMissingThumbnailsAsync(CancellationToken cancellationToken)
    {
        // A snapshot: reloading replaces the items, and stale ones may still get their preview harmlessly.
        foreach (var item in Items.Where(item => item.ThumbnailPath is null).ToList())
        {
            item.ThumbnailPath = await captureService.EnsureThumbnailAsync(item.Capture, cancellationToken);
        }
    }

    private async Task SplitCapturesAsync(CancellationToken cancellationToken)
    {
        foreach (var item in Items.ToList())
        {
            try
            {
                var split = await splitService.EnsurePagesAsync(item.Capture, cancellationToken);
                item.NeedsSplitCheck = split?.IsUncertain ?? false;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogWarning(exception, "Splitting capture {CaptureId} failed.", item.Capture.Id);
            }
        }
    }

    private void Renumber()
    {
        for (var index = 0; index < Items.Count; index++)
        {
            Items[index].Number = index + 1;
        }
    }
}
