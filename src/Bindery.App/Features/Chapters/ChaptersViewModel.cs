using System.Collections.ObjectModel;
using Bindery.App.Features.Shared;
using Bindery.App.Resources.Strings;
using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Core.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;

namespace Bindery.App.Features.Chapters;

/// <summary>
/// State of the chapter screen: the chapters of a book with the current suggestions, which can be renamed or
/// deleted, and the paragraphs of one photo at a time to choose where a new chapter starts.
/// </summary>
public sealed partial class ChaptersViewModel(
    IBookOutlineService outlines,
    IChapterRepository chapterRepository,
    ICaptureRepository captureRepository,
    IPageRepository pageRepository,
    ILogger<ChaptersViewModel> logger) : ObservableObject, IQueryAttributable
{
    /// <summary>Query parameter carrying the id of the book.</summary>
    public const string BookIdParameter = "bookId";

    /// <summary>Optional query parameter: choose a chapter start on this capture right away.</summary>
    public const string CaptureIdParameter = "captureId";

    /// <summary>A heading longer than this is shortened when it becomes the suggested title.</summary>
    private const int MaxDefaultTitleLength = 80;

    private IReadOnlyList<ScanCapture> _captures = [];
    private IReadOnlyList<Chapter> _chapters = [];
    private PagePlaces _places = PagePlaces.From([], []);
    private Dictionary<Guid, Guid> _captureOfPage = [];
    private ParagraphCatalog? _catalog;
    private Guid? _startCaptureId;
    private int _pickIndex;

    public Guid BookId { get; private set; }

    public ObservableCollection<ChapterListItem> Chapters { get; } = [];

    public ObservableCollection<ParagraphItem> Paragraphs { get; } = [];

    [ObservableProperty]
    public partial bool IsLoading { get; private set; }

    [ObservableProperty]
    public partial string CountText { get; private set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string? ErrorMessage { get; private set; }

    public bool HasError => ErrorMessage is not null;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsListing))]
    public partial bool IsPicking { get; private set; }

    public bool IsListing => !IsPicking;

    [ObservableProperty]
    public partial string PickPositionText { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool HasNoParagraphs { get; private set; }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(BookIdParameter, out var value) && Guid.TryParse(value?.ToString(), out var bookId))
        {
            BookId = bookId;
        }

        if (query.TryGetValue(CaptureIdParameter, out var capture) && Guid.TryParse(capture?.ToString(), out var captureId))
        {
            _startCaptureId = captureId;
        }
    }

    /// <summary>The title a new chapter at <paramref name="item"/> gets unless the user changes it.</summary>
    public string DefaultTitle(ParagraphItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (_catalog?.Find(item.PageId, item.Paragraph) is { Kind: TextParagraphKind.Heading } heading)
        {
            var text = heading.Text.Trim();

            return text.Length <= MaxDefaultTitleLength ? text : text[..MaxDefaultTitleLength].TrimEnd() + "…";
        }

        return string.Format(AppResources.Culture, AppResources.ChaptersDefaultTitleFormat, _chapters.Count + 1);
    }

    /// <summary>Starts a chapter the user chose at <paramref name="item"/> and returns to the chapter list.</summary>
    public async Task AddChapterAsync(ParagraphItem item, string title)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (string.IsNullOrWhiteSpace(title))
        {
            return;
        }

        if (_chapters.Any(chapter => chapter.StartPageId == item.PageId && chapter.StartParagraph == item.Paragraph && chapter.Source == ChapterSource.User))
        {
            ErrorMessage = AppResources.ChaptersAlreadyStarts;
            return;
        }

        await ChangeAsync(token => chapterRepository.AddAsync(item.PageId, item.Paragraph, title.Trim(), cancellationToken: token));
        IsPicking = false;
    }

    public Task RenameAsync(ChapterListItem item, string title)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (string.IsNullOrWhiteSpace(title))
        {
            return Task.CompletedTask;
        }

        return ChangeAsync(token => chapterRepository.RenameAsync(item.Chapter.Id, title.Trim(), token));
    }

    /// <summary>Makes a chapter a part or a part a chapter; either way it becomes the user's.</summary>
    public Task ToggleLevelAsync(ChapterListItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        var level = item.IsPart ? ChapterLevel.Chapter : ChapterLevel.Part;

        return ChangeAsync(token => chapterRepository.SetLevelAsync(item.Chapter.Id, level, token));
    }

    public Task DeleteAsync(ChapterListItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        return ChangeAsync(token => chapterRepository.DeleteAsync(item.Chapter.Id, token));
    }

    /// <summary>
    /// Shows the stored chapters at once, then composes the book text in the background, which brings the
    /// suggestions up to date and allows choosing new chapter starts.
    /// </summary>
    [RelayCommand]
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        ErrorMessage = null;

        try
        {
            _captures = await captureRepository.GetByBookAsync(BookId, cancellationToken);
            var pages = await pageRepository.GetByBookAsync(BookId, cancellationToken);
            _places = PagePlaces.From(_captures, pages);
            _captureOfPage = pages.ToDictionary(page => page.Id, page => page.CaptureId);
            ShowChapters(await chapterRepository.GetByBookAsync(BookId, cancellationToken));

            IsLoading = true;
            var outline = await Task.Run(() => outlines.LoadAsync(BookId, cancellationToken), cancellationToken);
            _catalog = new ParagraphCatalog(outline.Text, pages);
            ShowChapters(outline.Chapters);
            OpenRequestedCapture();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Loading the chapters failed.");
            ErrorMessage = AppResources.ChaptersLoadFailed;
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void StartPicking()
    {
        var lastStart = _chapters.Count > 0 ? CaptureIndexOf(_chapters[^1].StartPageId) : 0;
        ShowPick(Math.Max(lastStart, 0));
    }

    [RelayCommand]
    private void CancelPicking()
    {
        IsPicking = false;
    }

    [RelayCommand]
    private void Previous()
    {
        ShowPick(_pickIndex - 1);
    }

    [RelayCommand]
    private void Next()
    {
        ShowPick(_pickIndex + 1);
    }

    private void OpenRequestedCapture()
    {
        if (_startCaptureId is not { } captureId)
        {
            return;
        }

        _startCaptureId = null;
        var index = _captures.ToList().FindIndex(capture => capture.Id == captureId);

        if (index >= 0)
        {
            ShowPick(index);
        }
    }

    /// <summary>Shows the paragraphs of the photo at <paramref name="index"/>, kept within the book.</summary>
    private void ShowPick(int index)
    {
        if (_catalog is null || _captures.Count == 0)
        {
            return;
        }

        _pickIndex = Math.Clamp(index, 0, _captures.Count - 1);
        Paragraphs.Clear();

        foreach (var item in _catalog.ItemsOf(_captures[_pickIndex], _chapters, _places))
        {
            Paragraphs.Add(item);
        }

        HasNoParagraphs = Paragraphs.Count == 0;
        PickPositionText = string.Format(AppResources.Culture, AppResources.ChaptersPickPositionFormat, _pickIndex + 1, _captures.Count);
        IsPicking = true;
    }

    private int CaptureIndexOf(Guid pageId)
    {
        return _captureOfPage.TryGetValue(pageId, out var captureId)
            ? _captures.ToList().FindIndex(capture => capture.Id == captureId)
            : -1;
    }

    private async Task ChangeAsync(Func<CancellationToken, Task> operation)
    {
        ErrorMessage = null;

        try
        {
            await operation(CancellationToken.None);
            ShowChapters(await chapterRepository.GetByBookAsync(BookId, CancellationToken.None));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Changing the chapters failed.");
            ErrorMessage = AppResources.ChaptersChangeFailed;
        }
    }

    private void ShowChapters(IReadOnlyList<Chapter> chapters)
    {
        _chapters = chapters;
        Chapters.Clear();
        var afterPart = false;

        foreach (var chapter in chapters)
        {
            var isPart = chapter.Level == ChapterLevel.Part;
            Chapters.Add(new ChapterListItem(chapter, _places.Of(chapter.StartPageId), IsNested: afterPart && !isPart));
            afterPart |= isPart;
        }

        CountText = string.Format(AppResources.Culture, AppResources.ChaptersCountFormat, chapters.Count);
    }
}
