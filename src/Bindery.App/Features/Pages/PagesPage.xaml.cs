using Bindery.App.Features.BookDetails;
using Bindery.App.Features.Chapters;
using Bindery.App.Features.Export;
using Bindery.App.Features.Review;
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

        actions.AddRange([AppResources.PagesReviewTextAction, AppResources.PagesSetRole, AppResources.PagesStartChapter, AppResources.PagesSetCover]);
        actions.AddRange([AppResources.ScanRetake, AppResources.PagesInsertBefore, AppResources.PagesInsertAfter, toggleMode]);

        var action = await DisplayActionSheetAsync(title, AppResources.DialogCancel, AppResources.PagesDelete, [.. actions]);

        if (action == AppResources.PagesAdjustSplit)
        {
            await Shell.Current.GoToAsync(SplitFeatureServiceCollectionExtensions.GetRoute(_viewModel.BookId, item.Capture.Id));
        }
        else if (action == AppResources.PagesReviewTextAction)
        {
            await ReviewTextAsync(item);
        }
        else if (action == AppResources.PagesSetRole)
        {
            await ChooseRoleAsync(item);
        }
        else if (action == AppResources.PagesStartChapter)
        {
            await Shell.Current.GoToAsync(ChaptersFeatureServiceCollectionExtensions.GetStartRoute(_viewModel.BookId, item.Capture.Id));
        }
        else if (action == AppResources.PagesSetCover)
        {
            await ChooseCoverAsync(item);
        }
        else if (action == AppResources.ScanRetake)
        {
            await RetakeAsync(item);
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
            await ToggleModeAsync(item);
        }
        else if (action == AppResources.PagesDelete)
        {
            await ConfirmDeleteAsync(item);
        }
    }

    private async void OnReviewUncertainClicked(object? sender, EventArgs e)
    {
        if (_viewModel.FirstUncertainPageId is { } pageId)
        {
            await Shell.Current.GoToAsync(ReviewFeatureServiceCollectionExtensions.GetRoute(_viewModel.BookId, pageId));
        }
    }

    /// <summary>Asks which page of a double page (if it is one) to check, then opens the review there.</summary>
    private async Task ReviewTextAsync(PageGridItem item)
    {
        var (chosen, side) = await ChooseSideAsync(item, allowBoth: false);

        if (chosen && await _viewModel.FindPageAsync(item, side ?? PageSide.Single) is { } pageId)
        {
            await Shell.Current.GoToAsync(ReviewFeatureServiceCollectionExtensions.GetRoute(_viewModel.BookId, pageId));
        }
    }

    /// <summary>Retakes a photo, after a warning if text the user edited on it would be lost.</summary>
    private async Task RetakeAsync(PageGridItem item)
    {
        if (item.HasEditedText && !await ConfirmLosingEditsAsync(AppResources.EditsLostTitle, AppResources.RetakeEditedMessage, AppResources.ScanRetake))
        {
            return;
        }

        await Shell.Current.GoToAsync(ScanFeatureServiceCollectionExtensions.GetReplaceRoute(_viewModel.BookId, item.Capture.Id));
    }

    /// <summary>Switches between single and double page, after a warning if edited text would be lost.</summary>
    private async Task ToggleModeAsync(PageGridItem item)
    {
        if (item.HasEditedText && !await ConfirmLosingEditsAsync(AppResources.EditsLostTitle, AppResources.ModeEditedMessage, AppResources.ModeEditedAccept))
        {
            return;
        }

        await _viewModel.ToggleModeAsync(item);
    }

    private Task<bool> ConfirmLosingEditsAsync(string title, string message, string accept)
    {
        return DisplayAlertAsync(title, message, accept, AppResources.DialogCancel);
    }

    /// <summary>Back to the camera if the page overview was opened from it, else a new scan screen.</summary>
    private async void OnScanClicked(object? sender, EventArgs e)
    {
        var stack = Navigation.NavigationStack;
        var cameFromScan = stack.Count >= 2 && stack[^2] is ScanPage;

        await Shell.Current.GoToAsync(cameFromScan ? ".." : ScanFeatureServiceCollectionExtensions.GetRoute(_viewModel.BookId));
    }

    private async void OnExportClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(ExportFeatureServiceCollectionExtensions.GetRoute(_viewModel.BookId));
    }

    private async void OnBookDetailsClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(BookDetailsFeatureServiceCollectionExtensions.GetRoute(_viewModel.BookId));
    }

    /// <summary>Asks which page of a double page (if it is one) is the cover, then sets it.</summary>
    private async Task ChooseCoverAsync(PageGridItem item)
    {
        var (chosen, side) = await ChooseSideAsync(item, allowBoth: false);

        if (chosen)
        {
            await _viewModel.SetCoverAsync(item, side ?? PageSide.Single);
        }
    }

    /// <summary>Asks which page of a double page (if it is one) and which role, then sets it.</summary>
    private async Task ChooseRoleAsync(PageGridItem item)
    {
        var (chosen, side) = await ChooseSideAsync(item, allowBoth: true);

        if (!chosen)
        {
            return;
        }

        var names = PageRoleNames.All.Select(PageRoleNames.Name).ToArray();
        var roleChoice = await DisplayActionSheetAsync(AppResources.PagesRoleTitle, AppResources.DialogCancel, null, names);
        var index = Array.IndexOf(names, roleChoice);

        if (index >= 0)
        {
            await _viewModel.SetRoleAsync(item, side, PageRoleNames.All[index]);
        }
    }

    /// <summary>
    /// Asks which page of a double page is meant; a single page needs no question. The side is
    /// <see langword="null"/> for a single page or for both pages.
    /// </summary>
    /// <returns>Whether the user chose, and the side they chose.</returns>
    private async Task<(bool Chosen, PageSide? Side)> ChooseSideAsync(PageGridItem item, bool allowBoth)
    {
        if (!item.IsDoublePage)
        {
            return (true, null);
        }

        string[] choices = allowBoth
            ? [AppResources.PagesRoleSideLeft, AppResources.PagesRoleSideRight, AppResources.PagesRoleSideBoth]
            : [AppResources.PagesRoleSideLeft, AppResources.PagesRoleSideRight];
        var choice = await DisplayActionSheetAsync(AppResources.PagesRoleSideTitle, AppResources.DialogCancel, null, choices);

        if (choice == AppResources.PagesRoleSideLeft)
        {
            return (true, PageSide.Left);
        }

        if (choice == AppResources.PagesRoleSideRight)
        {
            return (true, PageSide.Right);
        }

        return (allowBoth && choice == AppResources.PagesRoleSideBoth, null);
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
