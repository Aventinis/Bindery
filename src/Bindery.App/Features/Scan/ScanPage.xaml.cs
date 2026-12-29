using Bindery.App.Features.Pages;

namespace Bindery.App.Features.Scan;

public partial class ScanPage : ContentPage
{
    private const uint FocusRingFadeMilliseconds = 900;
    private const string PortraitState = "Portrait";
    private const string LandscapeState = "Landscape";

    private readonly ScanViewModel _viewModel;
    private bool? _isLandscape;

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

    /// <summary>
    /// Switches between the portrait layout and the landscape one, where the navigation bar is hidden so the
    /// preview gets the full height (back still works with the system's back gesture).
    /// </summary>
    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);

        if (width <= 0 || height <= 0)
        {
            return;
        }

        var isLandscape = width > height;

        if (isLandscape == _isLandscape)
        {
            return;
        }

        _isLandscape = isLandscape;
        VisualStateManager.GoToState(Root, isLandscape ? LandscapeState : PortraitState);
        Shell.SetNavBarIsVisible(this, !isLandscape);
    }

    /// <summary>Back to the page overview if the camera was opened from it, else a new page overview.</summary>
    private async void OnPagesClicked(object? sender, EventArgs e)
    {
        var stack = Navigation.NavigationStack;
        var cameFromPages = stack.Count >= 2 && stack[^2] is PagesPage;

        await Shell.Current.GoToAsync(cameFromPages ? ".." : PagesFeatureServiceCollectionExtensions.GetRoute(_viewModel.BookId));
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
