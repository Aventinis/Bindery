using Bindery.App.Features.Scan;
using Bindery.App.Features.Split;
using Bindery.App.Resources.Strings;
using Bindery.Core.Models;

namespace Bindery.App.Features.Pages;

public partial class PagesPage : ContentPage
{
    private readonly PagesViewModel _viewModel;

    public PagesPage(PagesViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.StartWatching();

        // Reloads after returning from inserting or retaking; the view model handles its own errors.
        await _viewModel.LoadCommand.ExecuteAsync(null);
    }

    protected override void OnDisappearing()
    {
        _viewModel.StopWatching();
        _viewModel.LoadCommand.Cancel();
        base.OnDisappearing();
    }

    private async void OnReorderCompleted(object? sender, EventArgs e)
    {
        await _viewModel.SaveOrderCommand.ExecuteAsync(null);
    }

    private async void OnItemSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not PageGridItem item)
        {
            return;
        }

        PageGrid.SelectedItem = null;
        await ShowActionsAsync(item);
    }

    private async Task ShowActionsAsync(PageGridItem item)
    {
        var toggleMode = item.Capture.Mode == CaptureMode.DoublePage
            ? AppResources.PagesMakeSingle
            : AppResources.PagesMakeDouble;
        var title = string.Format(AppResources.Culture, AppResources.PagesPhotoTitle, item.Number);
        var actions = new List<string>();

        if (item.IsDoublePage)
        {
            actions.Add(AppResources.PagesAdjustSplit);
        }

        actions.AddRange([AppResources.ScanRetake, AppResources.PagesInsertBefore, AppResources.PagesInsertAfter, toggleMode]);

        var action = await DisplayActionSheetAsync(title, AppResources.DialogCancel, AppResources.PagesDelete, [.. actions]);

        if (action == AppResources.PagesAdjustSplit)
        {
            await Shell.Current.GoToAsync(SplitFeatureServiceCollectionExtensions.GetRoute(_viewModel.BookId, item.Capture.Id));
        }
        else if (action == AppResources.ScanRetake)
        {
            await Shell.Current.GoToAsync(ScanFeatureServiceCollectionExtensions.GetReplaceRoute(_viewModel.BookId, item.Capture.Id));
        }
        else if (action == AppResources.PagesInsertBefore)
        {
            await Shell.Current.GoToAsync(ScanFeatureServiceCollectionExtensions.GetInsertRoute(_viewModel.BookId, item.Number - 1));
        }
        else if (action == AppResources.PagesInsertAfter)
        {
            await Shell.Current.GoToAsync(ScanFeatureServiceCollectionExtensions.GetInsertRoute(_viewModel.BookId, item.Number));
        }
        else if (action == toggleMode)
        {
            await _viewModel.ToggleModeAsync(item);
        }
        else if (action == AppResources.PagesDelete)
        {
            await ConfirmDeleteAsync(item);
        }
    }

    private async Task ConfirmDeleteAsync(PageGridItem item)
    {
        var confirmed = await DisplayAlertAsync(
            string.Format(AppResources.Culture, AppResources.PagesDeleteTitle, item.Number),
            AppResources.PagesDeleteMessage,
            AppResources.PagesDelete,
            AppResources.DialogCancel);

        if (confirmed)
        {
            await _viewModel.DeleteAsync(item);
        }
    }
}
