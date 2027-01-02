using Bindery.App.Features.BookDetails;
using Bindery.App.Features.Export;
using Bindery.App.Features.Pages;
using Bindery.App.Features.Reader;
using Bindery.App.Features.Scan;
using Bindery.App.Resources.Strings;
using Microsoft.Extensions.Logging;

namespace Bindery.App.Features.Library;

public partial class LibraryPage : ContentPage
{
    private readonly LibraryViewModel _viewModel;
    private readonly ILogger<LibraryPage> _logger;

    public LibraryPage(LibraryViewModel viewModel, ILogger<LibraryPage> logger)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _logger = logger;
        BindingContext = viewModel;

#if DEBUG
        ToolbarItems.Add(new ToolbarItem { Text = "OCR lab", Order = ToolbarItemOrder.Secondary, Command = new Command(OpenOcrLab) });
#endif
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.StartWatching();

        // The view model handles its own errors; awaiting here only keeps the load in sequence.
        await _viewModel.LoadCommand.ExecuteAsync(null);
        await OfferInterruptedScanAsync();
    }

    /// <summary>
    /// Asks whether to go on scanning the book whose scan screen was open when the app was ended (#27). The library
    /// stays the start screen; the camera only opens when the user says so.
    /// </summary>
    private async Task OfferInterruptedScanAsync()
    {
        if (await _viewModel.TakeInterruptedScanAsync() is not { } session)
        {
            return;
        }

        var message = session.InsertPosition is { } position
            ? string.Format(AppResources.Culture, AppResources.ScanResumeInsertMessage, session.Title, position + 1)
            : string.Format(AppResources.Culture, AppResources.ScanResumeMessage, session.Title);
        var resume = await DisplayAlertAsync(AppResources.ScanResumeTitle, message, AppResources.ScanResumeAccept, AppResources.ScanResumeDecline);

        if (!resume)
        {
            return;
        }

        var route = session.InsertPosition is { } insertAt
            ? ScanFeatureServiceCollectionExtensions.GetInsertRoute(session.BookId, insertAt)
            : ScanFeatureServiceCollectionExtensions.GetRoute(session.BookId);

        await Shell.Current.GoToAsync(route);
    }

    protected override void OnDisappearing()
    {
        _viewModel.StopWatching();
        _viewModel.LoadCommand.Cancel();
        base.OnDisappearing();
    }

    private async void OnNewBookClicked(object? sender, EventArgs e)
    {
        var title = await DisplayPromptAsync(
            AppResources.LibraryNewBook,
            AppResources.LibraryNewBookMessage,
            AppResources.DialogCreate,
            AppResources.DialogCancel,
            placeholder: AppResources.LibraryNewBookDefaultTitle);

        // null means the dialog was cancelled; an empty title falls back to the default one.
        if (title is null)
        {
            return;
        }

        try
        {
            var bookId = await _viewModel.CreateBookAsync(title);
            await Shell.Current.GoToAsync(ScanFeatureServiceCollectionExtensions.GetRoute(bookId));
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Creating a book failed.");
        }
    }

    /// <summary>Opens a book: the reader once it was exported, else its pages, or the camera without photos.</summary>
    private async void OnBookSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not BookListItem book)
        {
            return;
        }

        BookList.SelectedItem = null;
        var route = book switch
        {
            { HasExport: true } => ReaderFeatureServiceCollectionExtensions.GetRoute(book.Id),
            { HasCaptures: true } => PagesFeatureServiceCollectionExtensions.GetRoute(book.Id),
            _ => ScanFeatureServiceCollectionExtensions.GetRoute(book.Id),
        };
        await Shell.Current.GoToAsync(route);
    }

    private async void OnBookActionsClicked(object? sender, EventArgs e)
    {
        if ((sender as BindableObject)?.BindingContext is not BookListItem book)
        {
            return;
        }

        var actions = new List<string>();

        if (book.HasCaptures)
        {
            actions.Add(AppResources.LibraryRead);
        }

        actions.Add(AppResources.LibraryContinueScanning);

        if (book.HasCaptures)
        {
            actions.Add(AppResources.LibraryOpenPages);
        }

        actions.Add(AppResources.LibraryRename);
        actions.Add(AppResources.PagesBookDetails);

        if (book.HasCaptures)
        {
            actions.Add(AppResources.PagesExport);
        }

        var action = await DisplayActionSheetAsync(book.Title, AppResources.DialogCancel, AppResources.LibraryDelete, [.. actions]);
        await RunActionAsync(book, action);
    }

    private async Task RunActionAsync(BookListItem book, string? action)
    {
        try
        {
            if (action == AppResources.LibraryRead)
            {
                await Shell.Current.GoToAsync(ReaderFeatureServiceCollectionExtensions.GetRoute(book.Id));
            }
            else if (action == AppResources.LibraryContinueScanning)
            {
                await Shell.Current.GoToAsync(ScanFeatureServiceCollectionExtensions.GetRoute(book.Id));
            }
            else if (action == AppResources.LibraryOpenPages)
            {
                await Shell.Current.GoToAsync(PagesFeatureServiceCollectionExtensions.GetRoute(book.Id));
            }
            else if (action == AppResources.LibraryRename)
            {
                await RenameAsync(book);
            }
            else if (action == AppResources.PagesBookDetails)
            {
                await Shell.Current.GoToAsync(BookDetailsFeatureServiceCollectionExtensions.GetRoute(book.Id));
            }
            else if (action == AppResources.PagesExport)
            {
                await Shell.Current.GoToAsync(ExportFeatureServiceCollectionExtensions.GetRoute(book.Id));
            }
            else if (action == AppResources.LibraryDelete)
            {
                await DeleteAsync(book);
            }
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "The library action {Action} failed for book {BookId}.", action, book.Id);
            await DisplayAlertAsync(book.Title, AppResources.LibraryActionFailed, AppResources.DialogOk);
        }
    }

    private async Task RenameAsync(BookListItem book)
    {
        var title = await DisplayPromptAsync(
            AppResources.LibraryRename,
            AppResources.LibraryRenameMessage,
            AppResources.DialogSave,
            AppResources.DialogCancel,
            initialValue: book.Title);

        await _viewModel.RenameAsync(book, title);
    }

    private async Task DeleteAsync(BookListItem book)
    {
        var confirmed = await DisplayAlertAsync(
            string.Format(AppResources.Culture, AppResources.LibraryDeleteTitleFormat, book.Title),
            AppResources.LibraryDeleteMessage,
            AppResources.LibraryDelete,
            AppResources.DialogCancel);

        if (confirmed)
        {
            await _viewModel.DeleteAsync(book);
        }
    }

#if DEBUG
    private static async void OpenOcrLab()
    {
        await Shell.Current.GoToAsync(OcrLab.OcrLabFeatureServiceCollectionExtensions.Route);
    }
#endif
}
