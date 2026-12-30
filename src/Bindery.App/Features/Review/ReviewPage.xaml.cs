using System.ComponentModel;
using Bindery.App.Features.Scan;
using Bindery.App.Resources.Strings;
using Microsoft.Maui.Controls.PlatformConfiguration.AndroidSpecific;
using AndroidPlatform = Microsoft.Maui.Controls.PlatformConfiguration.Android;
using Application = Microsoft.Maui.Controls.Application;

namespace Bindery.App.Features.Review;

public partial class ReviewPage : ContentPage
{
    private readonly ReviewViewModel _viewModel;

    public ReviewPage(ReviewViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
        viewModel.PropertyChanged += OnViewModelPropertyChanged;
        viewModel.PageShown += OnPageShown;
        viewModel.WordReplaced += OnWordReplaced;
        viewModel.WordSelected += OnWordSelected;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        SetKeyboardResizesScreen(true);
        _viewModel.StartWatching();
        Shell.Current.Navigating += OnShellNavigating;

        // Reloads after returning from a retake; the view model handles its own errors.
        await _viewModel.LoadCommand.ExecuteAsync(null);
    }

    protected override void OnDisappearing()
    {
        Shell.Current.Navigating -= OnShellNavigating;
        _viewModel.LoadCommand.Cancel();
        _viewModel.StopWatching();
        SetKeyboardResizesScreen(false);
        base.OnDisappearing();
    }

    /// <summary>
    /// While the review is shown the keyboard shrinks the screen (with the page's safe area) instead of covering
    /// the text and the buttons; other screens keep the default, which moves the screen up to the focused field.
    /// </summary>
    private static void SetKeyboardResizesScreen(bool resize)
    {
        var mode = resize ? WindowSoftInputModeAdjust.Resize : WindowSoftInputModeAdjust.Pan;
        Application.Current?.On<AndroidPlatform>().UseWindowSoftInputModeAdjust(mode);
    }

    /// <summary>Saves changed text before the screen is left, by the back button as well as by navigation.</summary>
    private async void OnShellNavigating(object? sender, ShellNavigatingEventArgs e)
    {
        if (!_viewModel.HasChanges)
        {
            return;
        }

        var deferral = e.GetDeferral();

        try
        {
            await _viewModel.SaveChangesAsync(CancellationToken.None);
        }
        finally
        {
            deferral.Complete();
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ReviewViewModel.ViewMode))
        {
            ApplyViewMode(_viewModel.ViewMode);
        }
    }

    /// <summary>A new page starts at the top of its text, with the keyboard closed.</summary>
    private void OnPageShown(object? sender, EventArgs e)
    {
        TextEditor.Unfocus();
        TextEditor.CursorPosition = 0;
    }

    /// <summary>After a word was replaced the text stays at that word instead of jumping to its end.</summary>
    private void OnWordReplaced(object? sender, int position)
    {
        TextEditor.CursorPosition = Math.Min(position, TextEditor.Text?.Length ?? 0);
    }

    /// <summary>
    /// Selects the chosen word in the text, with the keyboard open to correct it, and enlarges the image around it (it
    /// stays there while the keyboard resizes the screen).
    /// </summary>
    private void OnWordSelected(object? sender, ReviewWordSelection selection)
    {
        if (_viewModel.ShowText)
        {
            TextEditor.Focus();
            TextEditor.CursorPosition = selection.Position;
            TextEditor.SelectionLength = selection.Length;
        }

        if (selection.Bounds is { } bounds && _viewModel.ShowImage)
        {
            PageImage.FocusOn(bounds);
        }
    }

    /// <summary>Gives the whole area to the image or the text, or splits it between them.</summary>
    private void ApplyViewMode(ReviewViewMode mode)
    {
        var imageHeight = mode == ReviewViewMode.Text ? new GridLength(0) : GridLength.Star;
        var textHeight = mode == ReviewViewMode.Image ? new GridLength(0) : GridLength.Star;

        ContentArea.RowDefinitions[0].Height = imageHeight;
        ContentArea.RowDefinitions[1].Height = textHeight;
    }

    /// <summary>Retakes the photo of the page, after a warning if text the user edited on it would be lost.</summary>
    private async void OnRetakeClicked(object? sender, EventArgs e)
    {
        if (await _viewModel.PrepareRetakeAsync() is not { } retake)
        {
            return;
        }

        if (retake.HasEditedText && !await ConfirmLosingEditsAsync())
        {
            return;
        }

        await Shell.Current.GoToAsync(ScanFeatureServiceCollectionExtensions.GetReplaceRoute(_viewModel.BookId, retake.CaptureId));
    }

    private Task<bool> ConfirmLosingEditsAsync()
    {
        return DisplayAlertAsync(
            AppResources.EditsLostTitle,
            AppResources.RetakeEditedMessage,
            AppResources.ScanRetake,
            AppResources.DialogCancel);
    }

    private async void OnRevertClicked(object? sender, EventArgs e)
    {
        var confirmed = await DisplayAlertAsync(
            AppResources.ReviewRevertTitle,
            AppResources.ReviewRevertMessage,
            AppResources.ReviewRevert,
            AppResources.DialogCancel);

        if (confirmed)
        {
            await _viewModel.RevertAsync();
        }
    }
}
