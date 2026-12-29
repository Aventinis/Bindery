using Bindery.App.Features.Chapters;

namespace Bindery.App.Features.BookDetails;

public partial class BookDetailsPage : ContentPage
{
    private readonly BookDetailsViewModel _viewModel;

    public BookDetailsPage(BookDetailsViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // Reloads after returning from the chapters; the view model handles its own errors.
        await _viewModel.LoadCommand.ExecuteAsync(null);
    }

    private async void OnChaptersClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(ChaptersFeatureServiceCollectionExtensions.GetRoute(_viewModel.BookId));
    }
}
