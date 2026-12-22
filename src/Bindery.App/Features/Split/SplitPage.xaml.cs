using System.ComponentModel;

namespace Bindery.App.Features.Split;

public partial class SplitPage : ContentPage
{
    private const double LineWidth = 3;
    private const double HandleSize = 36;

    private readonly SplitViewModel _viewModel;
    private double _panStartX;

    public SplitPage(SplitViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // The view model handles its own errors.
        await _viewModel.LoadCommand.ExecuteAsync(null);
    }

    protected override async void OnDisappearing()
    {
        base.OnDisappearing();
        await _viewModel.LeaveAsync();
    }

    private Rect ImageArea => AspectFit.GetImageArea(_viewModel.ImageAspect, Overlay.Width, Overlay.Height);

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(SplitViewModel.SplitX)
            or nameof(SplitViewModel.ImageAspect)
            or nameof(SplitViewModel.PreviewPath))
        {
            UpdateLine();
        }
    }

    private void OnOverlaySizeChanged(object? sender, EventArgs e)
    {
        UpdateLine();
    }

    private void OnPanUpdated(object? sender, PanUpdatedEventArgs e)
    {
        var area = ImageArea;

        if (area.Width <= 0)
        {
            return;
        }

        if (e.StatusType == GestureStatus.Started)
        {
            _panStartX = area.X + (_viewModel.SplitX * area.Width);
        }
        else if (e.StatusType == GestureStatus.Running)
        {
            _viewModel.MoveLine((_panStartX + e.TotalX - area.X) / area.Width);
        }
    }

    private void OnOverlayTapped(object? sender, TappedEventArgs e)
    {
        var area = ImageArea;

        if (area.Width > 0 && e.GetPosition(Overlay) is { } position)
        {
            _viewModel.MoveLine((position.X - area.X) / area.Width);
        }
    }

    /// <summary>Places the line and its handle over the shown image.</summary>
    private void UpdateLine()
    {
        var area = ImageArea;
        var isVisible = area.Width > 0 && _viewModel.PreviewPath is not null;

        Line.IsVisible = isVisible;
        Handle.IsVisible = isVisible;

        if (!isVisible)
        {
            return;
        }

        var x = area.X + (_viewModel.SplitX * area.Width);
        var handleTop = area.Y + ((area.Height - HandleSize) / 2);

        AbsoluteLayout.SetLayoutBounds(Line, new Rect(x - (LineWidth / 2), area.Y, LineWidth, area.Height));
        AbsoluteLayout.SetLayoutBounds(Handle, new Rect(x - (HandleSize / 2), handleTop, HandleSize, HandleSize));
    }
}
