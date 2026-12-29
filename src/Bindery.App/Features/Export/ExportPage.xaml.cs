using Bindery.App.Features.Review;

namespace Bindery.App.Features.Export;

public partial class ExportPage : ContentPage
{
    private readonly ExportViewModel _viewModel;

    public ExportPage(ExportViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // Reloads after returning from the review; the view model handles its own errors.
        await _viewModel.LoadCommand.ExecuteAsync(null);
    }

    protected override void OnDisappearing()
    {
        _viewModel.LoadCommand.Cancel();
        base.OnDisappearing();
    }

    private async void OnReviewClicked(object? sender, EventArgs e)
    {
        if (_viewModel.FirstUncertainPageId is { } pageId)
        {
            await Shell.Current.GoToAsync(ReviewFeatureServiceCollectionExtensions.GetRoute(_viewModel.BookId, pageId));
        }
    }
}
