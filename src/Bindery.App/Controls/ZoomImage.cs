namespace Bindery.App.Controls;

/// <summary>
/// Shows an image file that fits the control and can be enlarged: a double tap switches between the whole image
/// and <see cref="DoubleTapZoom"/> times its size around the tapped spot, two fingers zoom freely up to
/// <see cref="MaxZoom"/>, and one finger moves the enlarged image. A new image starts fitted again. Frames
/// (<see cref="Marks"/>) can be drawn over the image, and <see cref="FocusOn"/> enlarges the image around one.
/// </summary>
/// <remarks>
/// The image is scaled and moved inside a clipped frame rather than scrolled: on Android a scroll view takes the
/// taps of an image larger than itself, so a double tap could not zoom out again.
/// </remarks>
public sealed class ZoomImage : ContentView
{
    public static readonly BindableProperty SourcePathProperty = BindableProperty.Create(
        nameof(SourcePath),
        typeof(string),
        typeof(ZoomImage),
        propertyChanged: OnSourcePathChanged);

    public static readonly BindableProperty ImagePixelSizeProperty = BindableProperty.Create(
        nameof(ImagePixelSize),
        typeof(Size),
        typeof(ZoomImage),
        default(Size),
        propertyChanged: OnMarksChanged);

    public static readonly BindableProperty MarksProperty = BindableProperty.Create(
        nameof(Marks),
        typeof(IReadOnlyList<ImageMark>),
        typeof(ZoomImage),
        propertyChanged: OnMarksChanged);

    /// <summary>The zoom a double tap switches to.</summary>
    public const double DoubleTapZoom = 2.5;

    /// <summary>The largest zoom.</summary>
    public const double MaxZoom = 5;

    /// <summary>Two taps at most this far apart in time …</summary>
    private const long DoubleTapMilliseconds = 350;

    /// <summary>… and in place (device-independent units) are a double tap.</summary>
    private const double DoubleTapDistance = 40;

    private readonly Image _image;
    private readonly GraphicsView _overlay;
    private readonly ImageMarkDrawable _drawable = new();
    private double _zoom = 1;
    private Point _offset;
    private Point _panStart;
    private long _lastTapTicks;
    private Point _lastTap;
    private Rect? _focus;

    public ZoomImage()
    {
        // Anchored at the top left: a point p of the image shows at p * zoom + offset.
        _image = new Image { Aspect = Aspect.AspectFit, AnchorX = 0, AnchorY = 0 };

        // The frames are drawn over the fitted image and moved and scaled with it.
        _overlay = new GraphicsView { Drawable = _drawable, InputTransparent = true, AnchorX = 0, AnchorY = 0 };

        // Double taps are found from single taps: MAUI reports only the first double tap of a view on Android.
        var tap = new TapGestureRecognizer();
        tap.Tapped += OnTapped;
        var pinch = new PinchGestureRecognizer();
        pinch.PinchUpdated += OnPinchUpdated;
        var pan = new PanGestureRecognizer();
        pan.PanUpdated += OnPanUpdated;

        var frame = new Grid { IsClippedToBounds = true, Children = { _image, _overlay } };
        frame.GestureRecognizers.Add(tap);
        frame.GestureRecognizers.Add(pinch);
        frame.GestureRecognizers.Add(pan);

        Content = frame;
        SizeChanged += OnSizeChanged;
    }

    /// <summary>The path of the image file to show, or <see langword="null"/> for none.</summary>
    public string? SourcePath
    {
        get => (string?)GetValue(SourcePathProperty);
        set => SetValue(SourcePathProperty, value);
    }

    /// <summary>The size of the image in pixels, which <see cref="Marks"/> refer to.</summary>
    public Size ImagePixelSize
    {
        get => (Size)GetValue(ImagePixelSizeProperty);
        set => SetValue(ImagePixelSizeProperty, value);
    }

    /// <summary>The frames to draw over the image, or <see langword="null"/> for none.</summary>
    public IReadOnlyList<ImageMark>? Marks
    {
        get => (IReadOnlyList<ImageMark>?)GetValue(MarksProperty);
        set => SetValue(MarksProperty, value);
    }

    /// <summary>
    /// Enlarges the image around <paramref name="bounds"/> (pixels of the image) and moves that spot to the middle; an
    /// image that is already enlarged further keeps its zoom. The spot stays in the middle when the control changes
    /// its size (e.g. the keyboard opens), until the user zooms or moves the image.
    /// </summary>
    public void FocusOn(Rect bounds)
    {
        _focus = bounds;

        if (_drawable.Fit(new Size(Width, Height)) is not { } fit)
        {
            return;
        }

        var (scale, origin) = fit;
        var centre = new Point(origin.X + (bounds.Center.X * scale), origin.Y + (bounds.Center.Y * scale));
        var zoom = Math.Max(_zoom, DoubleTapZoom);
        var middle = new Point(Width / 2, Height / 2);

        Apply(zoom, new Point(middle.X - (centre.X * zoom), middle.Y - (centre.Y * zoom)));
    }

    private static void OnMarksChanged(BindableObject bindable, object? oldValue, object? newValue)
    {
        var view = (ZoomImage)bindable;
        view._drawable.Marks = view.Marks ?? [];
        view._drawable.ImagePixelSize = view.ImagePixelSize;
        view._overlay.Invalidate();
    }

    private static void OnSourcePathChanged(BindableObject bindable, object? oldValue, object? newValue)
    {
        var view = (ZoomImage)bindable;
        view._image.Source = newValue is string path ? ImageSource.FromFile(path) : null;
        view._focus = null;
        view.Apply(1, default);
    }

    private void OnSizeChanged(object? sender, EventArgs e)
    {
        if (_focus is { } focus)
        {
            FocusOn(focus);
        }
        else
        {
            Apply(_zoom, _offset);
        }
    }

    /// <summary>A second tap close to the first one and soon after it is a double tap.</summary>
    private void OnTapped(object? sender, TappedEventArgs e)
    {
        var tapped = e.GetPosition(this) ?? new Point(Width / 2, Height / 2);
        var now = Environment.TickCount64;
        var isDouble = now - _lastTapTicks <= DoubleTapMilliseconds && tapped.Distance(_lastTap) <= DoubleTapDistance;

        if (isDouble)
        {
            _lastTapTicks = 0;
            OnDoubleTapped(tapped);
        }
        else
        {
            _lastTapTicks = now;
            _lastTap = tapped;
        }
    }

    private void OnDoubleTapped(Point tapped)
    {
        _focus = null;

        if (_zoom > 1)
        {
            Apply(1, default);
            return;
        }

        // The tapped spot moves to the middle of the control.
        var imagePoint = ToImage(tapped);
        var middle = new Point(Width / 2, Height / 2);

        Apply(DoubleTapZoom, new Point(middle.X - (imagePoint.X * DoubleTapZoom), middle.Y - (imagePoint.Y * DoubleTapZoom)));
    }

    private void OnPinchUpdated(object? sender, PinchGestureUpdatedEventArgs e)
    {
        if (e.Status != GestureStatus.Running)
        {
            return;
        }

        _focus = null;

        // The spot between the fingers stays where it is.
        var origin = new Point(e.ScaleOrigin.X * Width, e.ScaleOrigin.Y * Height);
        var imagePoint = ToImage(origin);
        var zoom = Math.Clamp(_zoom * e.Scale, 1, MaxZoom);

        Apply(zoom, new Point(origin.X - (imagePoint.X * zoom), origin.Y - (imagePoint.Y * zoom)));
    }

    private void OnPanUpdated(object? sender, PanUpdatedEventArgs e)
    {
        switch (e.StatusType)
        {
            case GestureStatus.Started:
                _panStart = _offset;
                break;
            case GestureStatus.Running when _zoom > 1:
                _focus = null;
                Apply(_zoom, new Point(_panStart.X + e.TotalX, _panStart.Y + e.TotalY));
                break;
        }
    }

    /// <summary>The point of the unscaled image shown at <paramref name="point"/> of the control.</summary>
    private Point ToImage(Point point)
    {
        return new Point((point.X - _offset.X) / _zoom, (point.Y - _offset.Y) / _zoom);
    }

    /// <summary>Shows the image at <paramref name="zoom"/>, moved by <paramref name="offset"/> but never past its edges.</summary>
    private void Apply(double zoom, Point offset)
    {
        _zoom = zoom;
        _offset = new Point(
            Math.Clamp(offset.X, Math.Min(0, Width - (Width * zoom)), 0),
            Math.Clamp(offset.Y, Math.Min(0, Height - (Height * zoom)), 0));

        _image.Scale = _zoom;
        _image.TranslationX = _offset.X;
        _image.TranslationY = _offset.Y;

        _overlay.Scale = _zoom;
        _overlay.TranslationX = _offset.X;
        _overlay.TranslationY = _offset.Y;
        _drawable.Zoom = _zoom;
        _overlay.Invalidate();
    }
}
