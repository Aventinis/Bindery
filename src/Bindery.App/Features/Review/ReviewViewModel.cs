using Bindery.App.Features.Shared;
using Bindery.App.Resources.Strings;
using Bindery.Core.Models;
using Bindery.Core.Processing;
using Bindery.Core.Storage;
using Bindery.Core.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Page = Bindery.Core.Models.Page;

namespace Bindery.App.Features.Review;

/// <summary>
/// State of the text review: one page at a time with the image text recognition saw and its text to correct,
/// stepping through the pages of the book text. Changes are saved when the user saves, steps to another page or
/// leaves. Probably misread words of the page are listed with a correction to apply or to keep the word.
/// </summary>
public sealed partial class ReviewViewModel(
    IPageReviewService reviews,
    IPageRepository pageRepository,
    ICaptureRepository captureRepository,
    IPageTextRepository textRepository,
    IBookProcessingService processing,
    ReviewImageCache images,
    ReviewWordSuggestions suggestions,
    ReviewWordMarks marks,
    ILogger<ReviewViewModel> logger) : ObservableObject, IQueryAttributable
{
    /// <summary>Query parameter carrying the id of the book.</summary>
    public const string BookIdParameter = "bookId";

    /// <summary>Query parameter carrying the id of the page to open first; optional.</summary>
    public const string PageIdParameter = "pageId";

    private List<Page> _pages = [];
    private Dictionary<Guid, PageTextStatus> _statuses = [];
    private PagePlaces? _places;
    private int _index = -1;
    private Guid? _pageId;
    private string _savedText = string.Empty;
    private CancellationTokenSource? _imageLoad;
    private PageReview? _review;

    /// <summary>Raised after another page is shown, so the view can start at the top of its text.</summary>
    public event EventHandler? PageShown;

    /// <summary>Raised after a word was replaced, with its place in the text, so the view can show it there.</summary>
    public event EventHandler<int>? WordReplaced;

    /// <summary>Raised after the user chose a marked word, so the view can select it and show it in the image.</summary>
    public event EventHandler<ReviewWordSelection>? WordSelected;

    public Guid BookId { get; private set; }

    /// <summary>The probably misread words of the page shown.</summary>
    public ReviewWordSuggestions Suggestions => suggestions;

    /// <summary>The uncertain words of the page shown and the frames of all marked words over its image.</summary>
    public ReviewWordMarks Marks => marks;

    [ObservableProperty]
    public partial string PositionText { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string StatusText { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsUncertain { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRoleText))]
    public partial string? RoleText { get; private set; }

    public bool HasRoleText => RoleText is not null;

    /// <summary>The text in the editor.</summary>
    [ObservableProperty]
    public partial string Text { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyPropertyChangedFor(nameof(IsReadOnly))]
    public partial bool IsEditable { get; private set; }

    public bool IsReadOnly => !IsEditable;

    [ObservableProperty]
    public partial bool CanRevert { get; private set; }

    [ObservableProperty]
    public partial string? ImagePath { get; private set; }

    [ObservableProperty]
    public partial bool IsImageLoading { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasImageMessage))]
    public partial string? ImageMessage { get; private set; }

    public bool HasImageMessage => ImageMessage is not null;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowImage), nameof(ShowText))]
    public partial ReviewViewMode ViewMode { get; private set; }

    public bool ShowImage => ViewMode != ReviewViewMode.Text;

    public bool ShowText => ViewMode != ReviewViewMode.Image;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PreviousCommand), nameof(NextCommand), nameof(NextUncertainCommand))]
    public partial bool IsBusy { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasInfo))]
    public partial string? InfoMessage { get; private set; }

    public bool HasInfo => InfoMessage is not null;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string? ErrorMessage { get; private set; }

    public bool HasError => ErrorMessage is not null;

    /// <summary>Whether the text in the editor differs from the saved one.</summary>
    public bool HasChanges => IsEditable && _pageId is not null && Text != _savedText;

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(BookIdParameter, out var book) && Guid.TryParse(book?.ToString(), out var bookId))
        {
            BookId = bookId;
        }

        if (query.TryGetValue(PageIdParameter, out var page) && Guid.TryParse(page?.ToString(), out var pageId))
        {
            _pageId = pageId;
        }
    }

    /// <summary>Follows the processing of the book, so a page still being recognized becomes editable.</summary>
    public void StartWatching()
    {
        processing.ProgressChanged += OnProgressChanged;
    }

    public void StopWatching()
    {
        processing.ProgressChanged -= OnProgressChanged;
        suggestions.Cancel();
        _imageLoad?.Cancel();
        images.Clear();
    }

    /// <summary>
    /// Loads the pages of the book text and shows the current page again – or, if it was retaken meanwhile, the
    /// page at the same place.
    /// </summary>
    [RelayCommand]
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        await RunBusyAsync(LoadPagesAndShowAsync, cancellationToken);
    }

    [RelayCommand(CanExecute = nameof(CanStep))]
    private Task PreviousAsync()
    {
        return StepToAsync(_index - 1);
    }

    [RelayCommand(CanExecute = nameof(CanStep))]
    private Task NextAsync()
    {
        return StepToAsync(_index + 1);
    }

    /// <summary>
    /// Steps to the next page with uncertain text or probably misread words after the current one, starting over at
    /// the end.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanStep))]
    private Task NextUncertainAsync()
    {
        for (var offset = 1; offset < _pages.Count; offset++)
        {
            var index = (_index + offset) % _pages.Count;
            var pageId = _pages[index].Id;
            var isUncertain = _statuses.TryGetValue(pageId, out var status) && status.IsUncertain;

            if (isUncertain || suggestions.Has(pageId))
            {
                return StepToAsync(index);
            }
        }

        InfoMessage = AppResources.ReviewNoUncertain;

        return Task.CompletedTask;
    }

    [RelayCommand(CanExecute = nameof(IsEditable))]
    private async Task SaveAsync()
    {
        if (await SaveChangesAsync(CancellationToken.None))
        {
            InfoMessage = AppResources.ReviewSaved;
        }
    }

    /// <summary>Replaces the misread word by the suggestion everywhere on the page; saved like any other change.</summary>
    [RelayCommand]
    private void ReplaceWord(WordSuggestion suggestion)
    {
        var position = suggestion.FindIn(Text);

        if (!IsEditable || position < 0)
        {
            return;
        }

        Text = suggestion.ApplyTo(Text);
        WordReplaced?.Invoke(this, position);
    }

    /// <summary>Keeps the word as it is: it gets no suggestion in this book again.</summary>
    [RelayCommand]
    private async Task KeepWordAsync(WordSuggestion suggestion)
    {
        ErrorMessage = null;

        try
        {
            await suggestions.KeepAsync(BookId, suggestion);
            RefreshMarks(Text);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Keeping a word in book {BookId} failed.", BookId);
            ErrorMessage = AppResources.ReviewSaveFailed;
        }
    }

    /// <summary>Selects a marked word in the text and shows where it is in the image.</summary>
    [RelayCommand]
    private void SelectWord(string word)
    {
        if (marks.Select(word) is not { } mark)
        {
            return;
        }

        var position = mark.FindIn(Text);

        if (position < 0)
        {
            return;
        }

        Rect? bounds = mark.Boxes.Count > 0
            ? new Rect(mark.Boxes[0].Left, mark.Boxes[0].Top, mark.Boxes[0].Width, mark.Boxes[0].Height)
            : null;

        WordSelected?.Invoke(this, new ReviewWordSelection(position, mark.Word.Length, bounds));
    }

    [RelayCommand]
    private void ToggleView()
    {
        ViewMode = ViewMode switch
        {
            ReviewViewMode.Split => ReviewViewMode.Image,
            ReviewViewMode.Image => ReviewViewMode.Text,
            _ => ReviewViewMode.Split,
        };
    }

    /// <summary>Saves the text if it changed; errors are shown, not thrown.</summary>
    /// <returns>Whether the text was saved.</returns>
    public async Task<bool> SaveChangesAsync(CancellationToken cancellationToken)
    {
        if (!HasChanges || _pageId is not { } pageId)
        {
            return false;
        }

        ErrorMessage = null;

        try
        {
            var saved = await reviews.SaveAsync(pageId, Text, cancellationToken);

            if (saved)
            {
                // Edited text counts as checked: the page has no suggestions any more.
                suggestions.Forget(pageId);
                ShowReview(await reviews.LoadAsync(pageId, cancellationToken));
            }
            else
            {
                _savedText = Text;
            }

            return saved;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Saving the text of page {PageId} failed.", pageId);
            ErrorMessage = AppResources.ReviewSaveFailed;

            return false;
        }
    }

    /// <summary>Throws the user's text away and shows the recognized text again.</summary>
    public async Task RevertAsync()
    {
        if (_pageId is not { } pageId)
        {
            return;
        }

        ErrorMessage = null;

        try
        {
            ShowReview(await reviews.RevertAsync(pageId, CancellationToken.None));
            InfoMessage = AppResources.ReviewReverted;
            LoadSuggestions();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Restoring the recognized text of page {PageId} failed.", pageId);
            ErrorMessage = AppResources.ReviewSaveFailed;
        }
    }

    /// <summary>
    /// Saves the text before the photo of the current page is retaken and returns that photo, and whether text
    /// the user edited on it (on either side) would be lost; <see langword="null"/> without a page.
    /// </summary>
    public async Task<(Guid CaptureId, bool HasEditedText)?> PrepareRetakeAsync()
    {
        if (_index < 0 || _index >= _pages.Count)
        {
            return null;
        }

        await SaveChangesAsync(CancellationToken.None);

        var captureId = _pages[_index].CaptureId;
        var capturePages = await pageRepository.GetByCaptureAsync(captureId, CancellationToken.None);
        var hasEditedText = false;

        foreach (var page in capturePages)
        {
            var text = await textRepository.GetAsync(page.Id, CancellationToken.None);
            hasEditedText |= text?.Source == PageTextSource.UserEdited;
        }

        return (captureId, hasEditedText);
    }

    private bool CanStep()
    {
        return !IsBusy;
    }

    private async Task StepToAsync(int index)
    {
        if (index < 0 || index >= _pages.Count || index == _index)
        {
            return;
        }

        await SaveChangesAsync(CancellationToken.None);
        await RunBusyAsync(cancellationToken => ShowPageAsync(index, cancellationToken), CancellationToken.None);
    }

    private async Task LoadPagesAndShowAsync(CancellationToken cancellationToken)
    {
        var bookPages = await pageRepository.GetByBookAsync(BookId, cancellationToken);
        var captures = await captureRepository.GetByBookAsync(BookId, cancellationToken);
        var opened = _pageId;

        _places = PagePlaces.From(captures, bookPages);
        _pages = [.. bookPages.Where(page => page.Role.IsBookText() || page.Id == opened)];
        await LoadStatusesAsync(cancellationToken);

        if (_pages.Count == 0)
        {
            PositionText = AppResources.ReviewNoPages;
            return;
        }

        var index = _pages.FindIndex(page => page.Id == opened);

        if (index < 0)
        {
            // The page was retaken or deleted: show the one at its place.
            index = Math.Clamp(_index, 0, _pages.Count - 1);
        }

        _index = -1;
        await ShowPageAsync(index, cancellationToken);
        LoadSuggestions();
    }

    private async Task LoadStatusesAsync(CancellationToken cancellationToken)
    {
        var statuses = await textRepository.GetStatusesByBookAsync(BookId, cancellationToken);
        _statuses = statuses.ToDictionary(status => status.PageId);
    }

    private async Task ShowPageAsync(int index, CancellationToken cancellationToken)
    {
        var page = _pages[index];
        var review = await reviews.LoadAsync(page.Id, cancellationToken);

        _index = index;
        _pageId = page.Id;
        _pages[index] = review.Page;
        ShowReview(review);
        PageShown?.Invoke(this, EventArgs.Empty);
        LoadImage(page.Id);
    }

    /// <summary>Shows the text and status of a page; the editor gets the stored text.</summary>
    private void ShowReview(PageReview review)
    {
        _review = review;
        InfoMessage = null;
        Text = review.Text;
        _savedText = review.Text;
        IsEditable = ReviewEditing.IsDone(review.Page);
        CanRevert = review.IsEdited && review.CanRevert;
        IsUncertain = review.IsUncertain;
        StatusText = ReviewStatusText.Of(review);
        RoleText = ReviewStatusText.Role(review.Page);

        var place = _places?.Of(review.Page.Id) ?? string.Empty;
        PositionText = string.Format(AppResources.Culture, AppResources.ReviewPositionFormat, _index + 1, _pages.Count, place);

        if (review.Source is { } source)
        {
            _statuses[review.Page.Id] = new PageTextStatus(review.Page.Id, source, review.Confidence);
        }

        RefreshMarks(Text);
    }

    partial void OnTextChanged(string value)
    {
        RefreshMarks(value);
    }

    /// <summary>Shows the suggestions and marked words of the page whose words still stand in <paramref name="text"/>.</summary>
    private void RefreshMarks(string text)
    {
        var review = _review?.Page.Id == _pageId ? _review : null;

        suggestions.Show(_pageId, text, IsEditable);
        marks.Update(review, suggestions.ForPage(_pageId), text, IsEditable);
    }

    /// <summary>Finds the probably misread words of the book in the background, then shows those of the page.</summary>
    private async void LoadSuggestions()
    {
        if (await suggestions.LoadAsync(BookId))
        {
            RefreshMarks(Text);
        }
    }

    /// <summary>Prepares the page's image in the background; a newer page cancels it.</summary>
    private async void LoadImage(Guid pageId)
    {
        _imageLoad?.Cancel();
        _imageLoad?.Dispose();
        var load = new CancellationTokenSource();
        _imageLoad = load;

        IsImageLoading = true;
        ImageMessage = null;

        try
        {
            var path = await images.PrepareAsync(pageId, load.Token);

            if (!load.IsCancellationRequested)
            {
                ImagePath = path;
            }
        }
        catch (OperationCanceledException)
        {
            // A newer page is loading.
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Preparing the image of page {PageId} failed.", pageId);
            ImagePath = null;
            ImageMessage = AppResources.ReviewImageFailed;
        }
        finally
        {
            if (_imageLoad == load)
            {
                IsImageLoading = false;
            }
        }
    }

    private void OnProgressChanged(object? sender, Guid bookId)
    {
        if (bookId == BookId && !IsEditable)
        {
            MainThread.BeginInvokeOnMainThread(RefreshCurrentPage);
        }
    }

    /// <summary>Shows the current page again once its recognition is over.</summary>
    private async void RefreshCurrentPage()
    {
        if (IsBusy || IsEditable || _pageId is not { } pageId)
        {
            return;
        }

        try
        {
            var review = await reviews.LoadAsync(pageId, CancellationToken.None);

            if (ReviewEditing.IsDone(review.Page) && _pageId == pageId)
            {
                _pages[_index] = review.Page;
                ShowReview(review);
            }
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Refreshing page {PageId} failed.", pageId);
        }
    }

    private async Task RunBusyAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken)
    {
        IsBusy = true;
        ErrorMessage = null;

        try
        {
            await operation(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // Leaving the screen cancels loading.
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Loading the text review failed.");
            ErrorMessage = AppResources.ReviewLoadFailed;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
