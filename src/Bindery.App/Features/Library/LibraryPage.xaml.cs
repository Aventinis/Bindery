namespace Bindery.App.Features.Library;

public partial class LibraryPage : ContentPage
{
    private readonly LibraryViewModel _viewModel;

    public LibraryPage(LibraryViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // The view model handles its own errors; awaiting here only keeps the load in sequence.
        await _viewModel.LoadCommand.ExecuteAsync(null);
    }
}
