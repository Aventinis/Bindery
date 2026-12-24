using Android.Content;
using Android.Runtime;
using Android.Views;
using AndroidX.Camera.Core;
using AndroidX.Camera.Core.ResolutionSelector;
using AndroidX.Camera.Lifecycle;
using AndroidX.Camera.View;
using AndroidX.Core.Content;
using AndroidX.Lifecycle;
using Bindery.Core.Scanning;
using Microsoft.Extensions.Logging;
using CameraXCamera = AndroidX.Camera.Core.ICamera;

namespace Bindery.App.Camera;

/// <summary>
/// <see cref="IScanCamera"/> on CameraX: the back camera at its highest 4:3 resolution, bound to the
/// activity's lifecycle (so it closes when the app goes to the background). Photos are written by
/// CameraX straight to their file.
/// </summary>
internal sealed partial class CameraXScanCamera(ILogger<CameraXScanCamera> logger) : IScanCamera
{
    private const int JpegQuality = 95;
    private const int FocusResetSeconds = 5;

    private ProcessCameraProvider? _provider;
    private readonly List<PreviewView> _previewViews = [];
    private CameraXCamera? _camera;
    private Preview? _preview;
    private ImageCapture? _imageCapture;
    private ScanOrientationTracker? _orientation;
    private bool _isSidewaysToScreen;
    private ScanFlashMode _flashMode = ScanFlashMode.Off;
    private bool _started;

    public event EventHandler? ReadyChanged;

    public event EventHandler? OrientationChanged;

    public bool IsReady => _camera is not null && _imageCapture is not null;

    public bool HasFlashUnit => _camera?.CameraInfo?.HasFlashUnit ?? false;

    public bool IsSidewaysToScreen => _isSidewaysToScreen;

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        var activity = Platform.CurrentActivity
            ?? throw new InvalidOperationException("There is no activity to bind the camera to.");

        _provider ??= await GetProviderAsync(activity).WaitAsync(cancellationToken);
        _started = true;

        if (_orientation is null)
        {
            _orientation = new ScanOrientationTracker(activity);
            _orientation.Changed += OnOrientationChanged;
        }

        _orientation.Enable();
        ApplyOrientation();

        Bind();
    }

    public void Stop()
    {
        _started = false;
        _orientation?.Disable();
        Unbind();
    }

    public async Task CaptureToFileAsync(string filePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        var imageCapture = _imageCapture
            ?? throw new InvalidOperationException("The camera is not ready.");
        var context = Platform.AppContext;
        var options = new ImageCapture.OutputFileOptions.Builder(new Java.IO.File(filePath)).Build();
        using var callback = new ImageSavedCallback();

        imageCapture.TakePicture(options, ContextCompat.GetMainExecutor(context), callback);

        await callback.Completion.WaitAsync(cancellationToken);
    }

    public void SetTorch(bool enabled)
    {
        _camera?.CameraControl?.EnableTorch(enabled);
    }

    public void SetFlashMode(ScanFlashMode mode)
    {
        _flashMode = mode;

        if (_imageCapture is not null)
        {
            _imageCapture.FlashMode = ToCameraXFlashMode(mode);
        }
    }

    /// <summary>
    /// The preview the camera shows in: the most recently attached one, which belongs to the page on
    /// top of the navigation stack. Pages further down keep their previews attached while hidden.
    /// </summary>
    private PreviewView? CurrentPreview => _previewViews.Count > 0 ? _previewViews[^1] : null;

    /// <summary>Called by the preview handler when its view is created.</summary>
    internal void AttachPreview(PreviewView previewView)
    {
        var previous = CurrentPreview;

        _previewViews.Remove(previewView);
        _previewViews.Add(previewView);
        RebindIfPreviewChanged(previous);
    }

    /// <summary>Called by the preview handler when its view goes away.</summary>
    internal void DetachPreview(PreviewView previewView)
    {
        var previous = CurrentPreview;

        _previewViews.Remove(previewView);
        RebindIfPreviewChanged(previous);
    }

    /// <summary>Focuses and meters on a point of the preview, given in its pixel coordinates.</summary>
    internal void FocusAt(float x, float y)
    {
        var control = _camera?.CameraControl;
        var point = CurrentPreview?.MeteringPointFactory?.CreatePoint(x, y);

        if (control is null || point is null)
        {
            return;
        }

        var builder = new FocusMeteringAction.Builder(point, FocusMeteringAction.FlagAf | FocusMeteringAction.FlagAe);
        builder.SetAutoCancelDuration(FocusResetSeconds, Java.Util.Concurrent.TimeUnit.Seconds!);
        control.StartFocusAndMetering(builder.Build()!);
    }

    private void RebindIfPreviewChanged(PreviewView? previous)
    {
        if (CurrentPreview == previous)
        {
            return;
        }

        // The camera may still draw into the preview of a page that is now hidden or gone.
        Unbind();

        try
        {
            Bind();
        }
        catch (Exception exception)
        {
            LogBindFailed(exception);
        }
    }

    private void Bind()
    {
        var previewView = CurrentPreview;

        if (!_started || _provider is null || previewView is null || IsReady)
        {
            return;
        }

        if (Platform.CurrentActivity is not ILifecycleOwner owner)
        {
            throw new InvalidOperationException("The current activity has no lifecycle to bind the camera to.");
        }

        var selector = CameraSelector.DefaultBackCamera
            ?? throw new InvalidOperationException("The device has no back camera.");
        var preview = CreatePreview();
        var imageCapture = CreateImageCapture();
        preview.SetSurfaceProvider(ContextCompat.GetMainExecutor(previewView.Context!), previewView.SurfaceProvider);

        _provider.UnbindAll();
        _camera = _provider.BindToLifecycle(owner, selector, preview, imageCapture);
        _preview = preview;
        _imageCapture = imageCapture;

        ReadyChanged?.Invoke(this, EventArgs.Empty);
    }

    private void Unbind()
    {
        var wasReady = IsReady;

        _provider?.UnbindAll();
        _camera = null;
        _preview = null;
        _imageCapture = null;

        if (wasReady)
        {
            ReadyChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    // The bindings declare every builder result as nullable; the builders mutate themselves, so their
    // setters are called as statements and only Build() is checked.
    private Preview CreatePreview()
    {
        var builder = new Preview.Builder();
        builder.SetResolutionSelector(CreateResolutionSelector(highest: false));

        if (_orientation is not null)
        {
            builder.SetTargetRotation((int)_orientation.DisplayRotation);
        }


        return builder.Build() ?? throw new InvalidOperationException("Creating the camera preview failed.");
    }

    private ImageCapture CreateImageCapture()
    {
        var builder = new ImageCapture.Builder();
        builder.SetCaptureMode(ImageCapture.CaptureModeMaximizeQuality);
        builder.SetJpegQuality(JpegQuality);
        builder.SetFlashMode(ToCameraXFlashMode(_flashMode));
        builder.SetResolutionSelector(CreateResolutionSelector(highest: true));

        // A new capture use case would otherwise start in the screen's rotation and only learn the phone's
        // orientation at its next turn: a photo taken right after rebinding could come out sideways.
        if (_orientation is not null)
        {
            builder.SetTargetRotation((int)_orientation.CaptureRotation);
        }

        return builder.Build() ?? throw new InvalidOperationException("Creating the photo capture failed.");
    }

    private static ResolutionSelector CreateResolutionSelector(bool highest)
    {
        // 4:3 is the full sensor area of almost all phone cameras.
        var builder = new ResolutionSelector.Builder();
        builder.SetAspectRatioStrategy(AspectRatioStrategy.Ratio43FallbackAutoStrategy!);

        if (highest)
        {
            builder.SetResolutionStrategy(ResolutionStrategy.HighestAvailableStrategy!);
        }

        return builder.Build() ?? throw new InvalidOperationException("Creating the resolution selector failed.");
    }

    private void OnOrientationChanged(object? sender, EventArgs e)
    {
        ApplyOrientation();
    }

    /// <summary>
    /// Photos follow the phone's orientation, the preview follows the screen's; both are set again whenever
    /// either changes, because the activity is not recreated when the screen rotates.
    /// </summary>
    private void ApplyOrientation()
    {
        if (_orientation is null)
        {
            return;
        }

        if (_imageCapture is not null)
        {
            _imageCapture.TargetRotation = (int)_orientation.CaptureRotation;
        }

        if (_preview is not null)
        {
            _preview.TargetRotation = (int)_orientation.DisplayRotation;
        }

        var isSideways = _orientation.IsSidewaysToScreen;

        if (isSideways != _isSidewaysToScreen)
        {
            _isSidewaysToScreen = isSideways;
            OrientationChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private static int ToCameraXFlashMode(ScanFlashMode mode)
    {
        return mode switch
        {
            ScanFlashMode.On => ImageCapture.FlashModeOn,
            ScanFlashMode.Auto => ImageCapture.FlashModeAuto,
            _ => ImageCapture.FlashModeOff,
        };
    }

    private static Task<ProcessCameraProvider> GetProviderAsync(Context context)
    {
        var future = ProcessCameraProvider.GetInstance(context);
        var completion = new TaskCompletionSource<ProcessCameraProvider>(TaskCreationOptions.RunContinuationsAsynchronously);

        void Complete()
        {
            try
            {
                completion.TrySetResult(future.Get().JavaCast<ProcessCameraProvider>()!);
            }
            catch (Exception exception)
            {
                completion.TrySetException(exception);
            }
        }

        future.AddListener(new Java.Lang.Runnable(Complete), ContextCompat.GetMainExecutor(context));

        return completion.Task;
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Binding the camera failed.")]
    private partial void LogBindFailed(Exception exception);
}
