using System.Collections.ObjectModel;
using Bindery.App.Resources.Strings;
using Bindery.Core.Models;
using Bindery.Core.Scanning;
using Bindery.Core.Splitting;
using Bindery.Core.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;

namespace Bindery.App.Features.Pages;

/// <summary>
/// State of the page overview: all captures of a book in reading order, which can be reordered, retaken,
/// switched between double and single page, or deleted.
/// </summary>
public sealed partial class PagesViewModel(
    ICaptureService captureService,
    IPageSplitService splitService,
    ICaptureRepository captureRepository,
    IBookRepository bookRepository,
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

            var captures = await captureService.GetCapturesAsync(BookId, cancellationToken);
            ShowCaptures(captures);
            await CreateMissingThumbnailsAsync(cancellationToken);
            await SplitCapturesAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Loading the page overview failed.");
        }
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
