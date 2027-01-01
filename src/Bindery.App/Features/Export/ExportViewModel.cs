using Bindery.App.Features.Shared;
using Bindery.App.Resources.Strings;
using Bindery.Core.Export;
using Bindery.Core.Processing;
using Bindery.Core.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;

namespace Bindery.App.Features.Export;

/// <summary>
/// State of the export screen: whether a stored e-book still matches the book, what the e-book will lack (pages
/// still in recognition, failed pages, uncertain text), making it, and handing it over by sharing or saving it to
/// the downloads folder.
/// </summary>
public sealed partial class ExportViewModel(
    IBookRepository bookRepository,
    IPageRepository pageRepository,
    IPageTextRepository textRepository,
    IBookProcessingService processing,
    IBookExportService exports,
    IDocumentSharing sharing,
    ILogger<ExportViewModel> logger) : ObservableObject, IQueryAttributable
{
    /// <summary>Query parameter carrying the id of the book.</summary>
    public const string BookIdParameter = "bookId";

    private BookExport? _export;

    public Guid BookId { get; private set; }

    [ObservableProperty]
    public partial string BookTitle { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string AuthorText { get; private set; } = string.Empty;

    /// <summary>Pages that are not recognized yet or failed: their text is missing from the e-book.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMissingText))]
    public partial string? MissingText { get; private set; }

    public bool HasMissingText => MissingText is not null;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasUncertainPages))]
    public partial string? UncertainText { get; private set; }

    public bool HasUncertainPages => UncertainText is not null;

    /// <summary>Whether a stored e-book exists and still matches the book.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasEbookState), nameof(IsEbookOutdated), nameof(EbookStateText))]
    public partial EbookState EbookState { get; private set; }

    public bool HasEbookState => EbookState != EbookState.None;

    public bool IsEbookOutdated => EbookState == EbookState.Outdated;

    public string? EbookStateText => EbookState switch
    {
        EbookState.Current => AppResources.ExportStateCurrent,
        EbookState.Outdated => AppResources.ExportStateOutdated,
        EbookState.Improvable => AppResources.ExportStateImprovable,
        _ => null,
    };

    /// <summary>The first page with uncertain text, where the review starts.</summary>
    public Guid? FirstUncertainPageId { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasExport))]
    public partial string? Summary { get; private set; }

    public bool HasExport => Summary is not null;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ExportCommand), nameof(ShareCommand), nameof(SaveToDownloadsCommand))]
    public partial bool IsBusy { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasInfo))]
    public partial string? InfoMessage { get; private set; }

    public bool HasInfo => InfoMessage is not null;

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

    /// <summary>Shows the book and what its e-book would lack.</summary>
    [RelayCommand]
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            var book = await bookRepository.GetAsync(BookId, cancellationToken);
            BookTitle = book?.Title ?? string.Empty;
            AuthorText = book?.Author is { Length: > 0 } author ? author : AppResources.ExportNoAuthor;
            EbookState = await exports.GetStateAsync(BookId, cancellationToken);

            var progress = await processing.GetProgressAsync(BookId, cancellationToken);
            var missing = progress.Remaining + progress.Failed;
            MissingText = missing == 0 ? null : string.Format(AppResources.Culture, AppResources.ExportMissingFormat, missing);

            var pages = await pageRepository.GetByBookAsync(BookId, cancellationToken);
            var statuses = (await textRepository.GetStatusesByBookAsync(BookId, cancellationToken)).ToDictionary(status => status.PageId);
            var uncertain = UncertainPages.Find(pages, statuses);
            FirstUncertainPageId = uncertain.Count > 0 ? uncertain[0].Id : null;
            UncertainText = uncertain.Count == 0 ? null : string.Format(AppResources.Culture, AppResources.ExportUncertainFormat, uncertain.Count);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Loading the export screen failed.");
            ErrorMessage = AppResources.ExportLoadFailed;
        }
    }

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private async Task ExportAsync()
    {
        await RunBusyAsync(MakeEbookAsync, AppResources.ExportFailed);
    }

    [RelayCommand(CanExecute = nameof(CanHandOver))]
    private async Task ShareAsync()
    {
        await RunBusyAsync(ShareEbookAsync, AppResources.ExportShareFailed);
    }

    [RelayCommand(CanExecute = nameof(CanHandOver))]
    private async Task SaveToDownloadsAsync()
    {
        await RunBusyAsync(SaveEbookAsync, AppResources.ExportSaveFailed);
    }

    private bool IsIdle()
    {
        return !IsBusy;
    }

    private bool CanHandOver()
    {
        return !IsBusy && _export is not null;
    }

    private async Task MakeEbookAsync()
    {
        _export = await exports.ExportAsync(BookId, CancellationToken.None);
        EbookState = await exports.GetStateAsync(BookId, CancellationToken.None);

        Summary = _export.ParagraphCount == 0 ? AppResources.ExportNoText : SummaryOf(_export);
    }

    private static string SummaryOf(BookExport export)
    {
        var cover = export.HasCover ? AppResources.ExportWithCover : AppResources.ExportWithoutCover;

        if (export.IllustrationCount == 0)
        {
            return string.Format(AppResources.Culture, AppResources.ExportSummaryFormat, export.FileName, export.ChapterCount, cover);
        }

        return string.Format(
            AppResources.Culture,
            AppResources.ExportSummaryWithIllustrationsFormat,
            export.FileName,
            export.ChapterCount,
            export.IllustrationCount,
            cover);
    }

    private async Task ShareEbookAsync()
    {
        if (_export is { } export)
        {
            await sharing.ShareAsync(export.FilePath, export.FileName, BookTitle, CancellationToken.None);
        }
    }

    private async Task SaveEbookAsync()
    {
        if (_export is { } export)
        {
            var name = await sharing.SaveToDownloadsAsync(export.FilePath, export.FileName, CancellationToken.None);
            InfoMessage = string.Format(AppResources.Culture, AppResources.ExportSavedFormat, name);
        }
    }

    private async Task RunBusyAsync(Func<Task> operation, string failure)
    {
        IsBusy = true;
        ErrorMessage = null;
        InfoMessage = null;

        try
        {
            await operation();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Exporting book {BookId} failed.", BookId);
            ErrorMessage = failure;
        }
        finally
        {
            IsBusy = false;
            ShareCommand.NotifyCanExecuteChanged();
            SaveToDownloadsCommand.NotifyCanExecuteChanged();
        }
    }
}
