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
        ToolbarItems.Add(new ToolbarItem { Text = "OCR lab", Command = new Command(OpenOcrLab) });
#endif
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.StartWatching();

        // The view model handles its own errors; awaiting here only keeps the load in sequence.
        await _viewModel.LoadCommand.ExecuteAsync(null);
    }

    protected override void OnDisappearing()
    {
        _viewModel.StopWatching();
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

    private async void OnBookSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not BookListItem book)
        {
            return;
        }

        BookList.SelectedItem = null;
        await Shell.Current.GoToAsync(ScanFeatureServiceCollectionExtensions.GetRoute(book.Id));
    }

#if DEBUG
    private static async void OpenOcrLab()
    {
        await Shell.Current.GoToAsync(OcrLab.OcrLabFeatureServiceCollectionExtensions.Route);
    }
#endif
}
