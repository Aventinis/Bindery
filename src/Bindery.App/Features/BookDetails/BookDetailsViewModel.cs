using System.Collections.ObjectModel;
using Bindery.App.Features.Shared;
using Bindery.App.Resources.Strings;
using Bindery.Core.Models;
using Bindery.Core.Scanning;
using Bindery.Core.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;

namespace Bindery.App.Features.BookDetails;

/// <summary>
/// State of the book details screen: title, author and language of a book, its cover and how many chapters
/// it has.
/// </summary>
public sealed partial class BookDetailsViewModel(
    IBookRepository bookRepository,
    IPageRepository pageRepository,
    IChapterRepository chapterRepository,
    ICaptureService captureService,
    ILogger<BookDetailsViewModel> logger) : ObservableObject, IQueryAttributable
{
    /// <summary>Query parameter carrying the id of the book.</summary>
    public const string BookIdParameter = "bookId";

    private Book? _book;

    public Guid BookId { get; private set; }

    [ObservableProperty]
    public partial string BookTitle { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Author { get; set; } = string.Empty;

    public ObservableCollection<LanguageOption> Languages { get; } = [];

    [ObservableProperty]
    public partial LanguageOption? SelectedLanguage { get; set; }

    [ObservableProperty]
    public partial string? CoverThumbnailPath { get; private set; }

    [ObservableProperty]
    public partial string CoverText { get; private set; } = string.Empty;

    /// <summary>Whether the user chose a cover; otherwise the first page is the cover.</summary>
    [ObservableProperty]
    public partial bool HasChosenCover { get; private set; }

    [ObservableProperty]
    public partial string ChaptersText { get; private set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMessage))]
    public partial string? Message { get; private set; }

    public bool HasMessage => Message is not null;

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(BookIdParameter, out var value) && Guid.TryParse(value?.ToString(), out var bookId))
        {
            BookId = bookId;
        }
    }

    [RelayCommand]
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            _book = await bookRepository.GetAsync(BookId, cancellationToken);

            if (_book is null)
            {
                return;
            }

            BookTitle = _book.Title;
            Author = _book.Author ?? string.Empty;
            ShowLanguages(_book.Language);
            await ShowCoverAsync(_book.CoverPageId, cancellationToken);

            var chapters = await chapterRepository.GetByBookAsync(BookId, cancellationToken);
            ChaptersText = string.Format(AppResources.Culture, AppResources.BookDetailsChaptersFormat, chapters.Count);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Loading the book details failed.");
        }
    }

    [RelayCommand]
    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        if (_book is null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(BookTitle))
        {
            Message = AppResources.BookDetailsTitleRequired;
            return;
        }

        var changed = _book with
        {
            Title = BookTitle.Trim(),
            Author = string.IsNullOrWhiteSpace(Author) ? null : Author.Trim(),
            Language = SelectedLanguage?.Tag,
        };

        await RunAsync(async token => _book = await bookRepository.UpdateAsync(changed, token), cancellationToken);
        Message ??= AppResources.BookDetailsSaved;
    }

    [RelayCommand]
    private async Task ResetCoverAsync(CancellationToken cancellationToken)
    {
        if (_book is null)
        {
            return;
        }

        var changed = _book with { CoverPageId = null };

        await RunAsync(async token => _book = await bookRepository.UpdateAsync(changed, token), cancellationToken);
        await ShowCoverAsync(_book.CoverPageId, cancellationToken);
    }

    private void ShowLanguages(string? current)
    {
        Languages.Clear();

        foreach (var option in LanguageOption.All(current))
        {
            Languages.Add(option);
        }

        SelectedLanguage = Languages.FirstOrDefault(option => option.Tag == current) ?? Languages[0];
    }

    /// <summary>Shows the preview of the photo with the cover page – the chosen one or the first page.</summary>
    private async Task ShowCoverAsync(Guid? coverPageId, CancellationToken cancellationToken)
    {
        var captures = await captureService.GetCapturesAsync(BookId, cancellationToken);
        var pages = await pageRepository.GetByBookAsync(BookId, cancellationToken);
        var cover = pages.FirstOrDefault(page => page.Id == coverPageId) ?? pages.FirstOrDefault();

        HasChosenCover = coverPageId is not null && cover?.Id == coverPageId;

        if (cover is null)
        {
            CoverThumbnailPath = captures.Count > 0 ? captures[0].ThumbnailPath : null;
            CoverText = AppResources.BookDetailsNoPages;
            return;
        }

        var places = PagePlaces.From([.. captures.Select(capture => capture.Capture)], pages);
        CoverThumbnailPath = captures.FirstOrDefault(capture => capture.Capture.Id == cover.CaptureId)?.ThumbnailPath;
        CoverText = HasChosenCover
            ? places.Of(cover.Id)
            : string.Format(AppResources.Culture, AppResources.BookDetailsCoverDefaultFormat, places.Of(cover.Id));
    }

    private async Task RunAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken)
    {
        Message = null;

        try
        {
            await operation(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Saving the book details failed.");
            Message = AppResources.BookDetailsSaveFailed;
        }
    }
}
