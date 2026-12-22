using Bindery.App.Features.Pages;

namespace Bindery.App.Features.Scan;

public partial class ScanPage : ContentPage
{
    private const uint FocusRingFadeMilliseconds = 900;

    private readonly ScanViewModel _viewModel;

    public ScanPage(ScanViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
        viewModel.RecentCaptures.CollectionChanged += OnRecentCapturesChanged;
        viewModel.ReplaceCompleted += OnReplaceCompleted;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // The page overview is reached from the normal scan screen only, not while inserting or retaking.
        if (!_viewModel.IsAppending)
        {
            ToolbarItems.Remove(PagesToolbarItem);
        }

        // The view model handles its own errors; awaiting here only keeps the start in sequence.
        await _viewModel.AppearCommand.ExecuteAsync(null);
    }

    protected override void OnDisappearing()
    {
        _viewModel.Disappear();
        base.OnDisappearing();
    }

    private async void OnPagesClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(PagesFeatureServiceCollectionExtensions.GetRoute(_viewModel.BookId));
    }

    private async void OnReplaceCompleted(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }

    private async void OnFocusRequested(object? sender, Point point)
    {
        FocusRing.TranslationX = point.X - (FocusRing.WidthRequest / 2);
        FocusRing.TranslationY = point.Y - (FocusRing.HeightRequest / 2);
        FocusRing.Opacity = 1;

        await FocusRing.FadeToAsync(0, FocusRingFadeMilliseconds, Easing.CubicIn);
    }

    private void OnRecentCapturesChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        if (_viewModel.RecentCaptures.Count > 0)
        {
            RecentStrip.ScrollTo(_viewModel.RecentCaptures.Count - 1, position: ScrollToPosition.End, animate: false);
        }
    }
}
