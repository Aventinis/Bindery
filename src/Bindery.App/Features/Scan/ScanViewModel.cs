using System.Collections.ObjectModel;
using System.Diagnostics;
using Bindery.App.Resources.Strings;
using Bindery.App.Resources.Styles;
using Bindery.Core.Models;
using Bindery.Core.Processing;
using Bindery.Core.Scanning;
using Bindery.Core.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;

namespace Bindery.App.Features.Scan;

/// <summary>
/// State of the scan screen: camera controls, capture mode, counter and the latest captures of one book.
/// </summary>
public sealed partial class ScanViewModel : ObservableObject, IQueryAttributable
{
    private const int RecentCaptureCount = 10;

    private readonly IScanCamera _camera;
    private readonly ICaptureService _captureService;
    private readonly IBookRepository _bookRepository;
    private readonly ICaptureRepository _captureRepository;
    private readonly IBookProcessingService _processing;
    private readonly ICaptureSharpnessCheck _sharpnessCheck;
    private readonly IScanSessionRecovery _sessionRecovery;
    private readonly ILogger<ScanViewModel> _logger;
    private ScanTarget _target = ScanTarget.FromQuery(new Dictionary<string, object>());
    private bool _targetModeApplied;
    private bool _isFinished;
    private CancellationTokenSource? _sharpnessCancellation;

    public ScanViewModel(
        IScanCamera camera,
        ICaptureService captureService,
        IBookRepository bookRepository,
        ICaptureRepository captureRepository,
        IBookProcessingService processing,
        ICaptureSharpnessCheck sharpnessCheck,
        IScanSessionRecovery sessionRecovery,
        ILogger<ScanViewModel> logger)
    {
        _camera = camera;
        _captureService = captureService;
        _bookRepository = bookRepository;
        _captureRepository = captureRepository;
        _processing = processing;
        _sharpnessCheck = sharpnessCheck;
        _sessionRecovery = sessionRecovery;
        _logger = logger;
    }

    /// <summary>Raised after a retaken capture was stored; the screen then returns to where it came from.</summary>
    public event EventHandler? ReplaceCompleted;

    public Guid BookId => _target.BookId;

    /// <summary>Whether photos are appended; retake/delete of the last capture only make sense then.</summary>
    public bool IsAppending => _target.Kind == ScanTargetKind.Append;

    public ObservableCollection<RecentCaptureItem> RecentCaptures { get; } = [];

    [ObservableProperty]
    public partial string BookTitle { get; private set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CounterText))]
    public partial int CaptureCount { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CounterText))]
    public partial int PageCount { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ModeText), nameof(IsDoublePageMode), nameof(IsFoldGuideVertical), nameof(IsFoldGuideHorizontal))]
    public partial CaptureMode Mode { get; private set; } = CaptureMode.DoublePage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TorchText), nameof(TorchIcon))]
    public partial bool IsTorchOn { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FlashText), nameof(FlashIcon))]
    public partial ScanFlashMode FlashMode { get; private set; } = ScanFlashMode.Off;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanCapture), nameof(CanEditLast))]
    [NotifyCanExecuteChangedFor(nameof(CaptureCommand), nameof(RetakeCommand), nameof(DeleteLastCommand), nameof(RetakeBlurryCommand))]
    public partial bool IsCameraReady { get; private set; }

    [ObservableProperty]
    public partial bool HasFlashUnit { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanCapture), nameof(CanEditLast))]
    [NotifyCanExecuteChangedFor(nameof(CaptureCommand), nameof(RetakeCommand), nameof(DeleteLastCommand), nameof(RetakeBlurryCommand))]
    public partial bool IsBusy { get; private set; }

    [ObservableProperty]
    public partial bool IsPermissionDenied { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string? ErrorMessage { get; private set; }

    public bool HasError => ErrorMessage is not null;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTargetHint))]
    public partial string? TargetHint { get; private set; }

    public bool HasTargetHint => TargetHint is not null;

    /// <summary>The hint for the latest photo if it came out blurry; a suggestion only, scanning goes on.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasBlurryHint))]
    [NotifyCanExecuteChangedFor(nameof(RetakeBlurryCommand))]
    public partial BlurryCaptureHint? BlurryHint { get; private set; }

    public bool HasBlurryHint => BlurryHint is not null;

    public string CounterText => string.Format(AppResources.Culture, AppResources.ScanCounterFormat, CaptureCount, PageCount);

    public bool IsDoublePageMode => Mode == CaptureMode.DoublePage;

    /// <summary>
    /// Whether the photo is turned by 90° relative to the screen (phone turned, screen not rotated).
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFoldGuideVertical), nameof(IsFoldGuideHorizontal))]
    public partial bool IsSidewaysToScreen { get; private set; }

    /// <summary>
    /// The fold of a double page runs from top to bottom of the photo. The guide shows it as a vertical line,
    /// or as a horizontal one when the photo is sideways to the screen.
    /// </summary>
    public bool IsFoldGuideVertical => IsDoublePageMode && !IsSidewaysToScreen;

    /// <inheritdoc cref="IsFoldGuideVertical"/>
    public bool IsFoldGuideHorizontal => IsDoublePageMode && IsSidewaysToScreen;

    /// <summary>Thumbnail of the newest capture, shown in landscape instead of the strip of recent captures.</summary>
    [ObservableProperty]
    public partial string? LatestThumbnailPath { get; private set; }

    public string ModeText => Mode == CaptureMode.DoublePage ? AppResources.ScanModeDouble : AppResources.ScanModeSingle;

    public string TorchText => IsTorchOn ? AppResources.ScanTorchOn : AppResources.ScanTorchOff;

    public string FlashText => FlashMode switch
    {
        ScanFlashMode.Auto => AppResources.ScanFlashAuto,
        ScanFlashMode.On => AppResources.ScanFlashOn,
        _ => AppResources.ScanFlashOff,
    };

    /// <summary>The icon of the torch button: the light as it is now.</summary>
    public string TorchIcon => IsTorchOn ? IconGlyphs.TorchOn : IconGlyphs.TorchOff;

    /// <summary>The icon of the flash button: the flash mode as it is now.</summary>
    public string FlashIcon => FlashMode switch
    {
        ScanFlashMode.Auto => IconGlyphs.FlashAuto,
        ScanFlashMode.On => IconGlyphs.FlashOn,
        _ => IconGlyphs.FlashOff,
    };

    public bool CanCapture => IsCameraReady && !IsBusy && !_isFinished;

    public bool CanEditLast => IsAppending && !IsBusy && CaptureCount > 0;

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        _target = ScanTarget.FromQuery(query);
        _targetModeApplied = false;
        _isFinished = false;
        OnPropertyChanged(nameof(IsAppending));
    }

    /// <summary>Asks for the camera permission, opens the camera and loads the book's progress.</summary>
    [RelayCommand]
    private async Task AppearAsync(CancellationToken cancellationToken)
    {
        ErrorMessage = null;
        RememberSession();

        // Subscribed only while the screen is shown: the camera is a singleton and would otherwise keep
        // every view model alive.
        _camera.ReadyChanged -= OnCameraReadyChanged;
        _camera.ReadyChanged += OnCameraReadyChanged;
        _camera.OrientationChanged -= OnCameraOrientationChanged;
        _camera.OrientationChanged += OnCameraOrientationChanged;
        await ApplyTargetModeAsync(cancellationToken);
        await LoadAsync(cancellationToken);

        var status = await Permissions.RequestAsync<Permissions.Camera>();
        IsPermissionDenied = status != PermissionStatus.Granted;

        if (IsPermissionDenied)
        {
            return;
        }

        // Android 13 and newer show the notification of recognition in the background only with this permission.
        // Processing goes on without it, so the answer does not matter here.
        if (OperatingSystem.IsAndroidVersionAtLeast(33))
        {
            await Permissions.RequestAsync<Permissions.PostNotifications>();
        }

        try
        {
            await _camera.StartAsync(cancellationToken);
            _camera.SetFlashMode(FlashMode);
            UpdateCameraState();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Starting the camera failed.");
            ErrorMessage = AppResources.ScanCameraFailed;
        }
    }

    /// <summary>Releases the camera when the screen is left; a session left on purpose is not offered again.</summary>
    public void Disappear()
    {
        _sessionRecovery.Forget();
        _camera.ReadyChanged -= OnCameraReadyChanged;
        _camera.OrientationChanged -= OnCameraOrientationChanged;
        _camera.Stop();
        IsCameraReady = false;
        IsTorchOn = false;
        DismissBlurryHint();
    }

    /// <summary>
    /// Remembers this screen, so it is offered again if the app is ended while it is open (#27). A retake is a single
    /// photo and is not offered again.
    /// </summary>
    private void RememberSession()
    {
        switch (_target.Kind)
        {
            case ScanTargetKind.Append:
                _sessionRecovery.Remember(_target.BookId, insertPosition: null);
                break;

            case ScanTargetKind.Insert:
                _sessionRecovery.Remember(_target.BookId, _target.InsertPosition);
                break;

            default:
                _sessionRecovery.Forget();
                break;
        }
    }

    [RelayCommand(CanExecute = nameof(CanCapture))]
    private async Task CaptureAsync(CancellationToken cancellationToken)
    {
        await RunBusyAsync(TakePhotoAsync, cancellationToken);
    }

    [RelayCommand(CanExecute = nameof(CanRetake))]
    private async Task RetakeAsync(CancellationToken cancellationToken)
    {
        await RunBusyAsync(ReplaceLastAsync, cancellationToken);
    }

    [RelayCommand(CanExecute = nameof(CanEditLast))]
    private async Task DeleteLastAsync(CancellationToken cancellationToken)
    {
        await RunBusyAsync(RemoveLastAsync, cancellationToken);
    }

    /// <summary>Takes the blurry photo again: the new one replaces it at its position.</summary>
    [RelayCommand(CanExecute = nameof(CanRetakeBlurry))]
    private async Task RetakeBlurryAsync(CancellationToken cancellationToken)
    {
        var blurry = BlurryHint?.Capture;
        DismissBlurryHint();

        if (blurry is null)
        {
            return;
        }

        await RunBusyAsync(ReplaceBlurryAsync, cancellationToken);

        async Task ReplaceBlurryAsync(CancellationToken token)
        {
            var replacement = await _captureService.ReplaceCaptureAsync(blurry.Id, blurry.Mode, token);
            StartSharpnessCheck(replacement.Capture);
        }
    }

    [RelayCommand]
    private void KeepBlurry()
    {
        DismissBlurryHint();
    }

    [RelayCommand]
    private void ToggleMode()
    {
        Mode = Mode == CaptureMode.DoublePage ? CaptureMode.SinglePage : CaptureMode.DoublePage;
    }

    [RelayCommand]
    private void ToggleTorch()
    {
        IsTorchOn = !IsTorchOn;
        _camera.SetTorch(IsTorchOn);
    }

    [RelayCommand]
    private void CycleFlash()
    {
        FlashMode = FlashMode switch
        {
            ScanFlashMode.Off => ScanFlashMode.Auto,
            ScanFlashMode.Auto => ScanFlashMode.On,
            _ => ScanFlashMode.Off,
        };
        _camera.SetFlashMode(FlashMode);
    }

    [RelayCommand]
    private static void OpenSettings()
    {
        AppInfo.ShowSettingsUI();
    }

    private bool CanRetake()
    {
        return IsAppending && CanCapture && CaptureCount > 0;
    }

    private bool CanRetakeBlurry()
    {
        return HasBlurryHint && CanCapture;
    }

    private async Task TakePhotoAsync(CancellationToken cancellationToken)
    {
        // A new photo means the book has moved on: a hint for the previous one no longer helps.
        DismissBlurryHint();

        switch (_target.Kind)
        {
            case ScanTargetKind.Insert:
                var inserted = await _captureService.InsertCaptureAsync(_target.BookId, _target.InsertPosition, Mode, cancellationToken);
                _target.AdvanceInsertPosition();
                RememberSession();
                StartSharpnessCheck(inserted.Capture);
                break;

            case ScanTargetKind.Replace:
                await _captureService.ReplaceCaptureAsync(_target.ReplacedCaptureId, Mode, cancellationToken);

                // The replaced capture is gone; a second photo here would have nothing to replace.
                _isFinished = true;
                ReplaceCompleted?.Invoke(this, EventArgs.Empty);
                break;

            default:
                var appended = await _captureService.CaptureAsync(_target.BookId, Mode, cancellationToken);
                StartSharpnessCheck(appended.Capture);
                break;
        }
    }

    private async Task ReplaceLastAsync(CancellationToken cancellationToken)
    {
        DismissBlurryHint();
        await _captureService.DeleteLastCaptureAsync(_target.BookId, cancellationToken);
        var retaken = await _captureService.CaptureAsync(_target.BookId, Mode, cancellationToken);
        StartSharpnessCheck(retaken.Capture);
    }

    private async Task RemoveLastAsync(CancellationToken cancellationToken)
    {
        DismissBlurryHint();
        await _captureService.DeleteLastCaptureAsync(_target.BookId, cancellationToken);
    }

    /// <summary>
    /// Checks the photo's sharpness in the background, so the shutter is ready again at once. Only the latest
    /// check may show its hint; a newer photo, a retake or leaving the screen cancels it.
    /// </summary>
    private void StartSharpnessCheck(ScanCapture capture)
    {
        _sharpnessCancellation?.Cancel();
        _sharpnessCancellation?.Dispose();
        _sharpnessCancellation = new CancellationTokenSource();
        _ = ShowSharpnessAsync(capture, _sharpnessCancellation.Token);
    }

    private async Task ShowSharpnessAsync(ScanCapture capture, CancellationToken cancellationToken)
    {
        try
        {
            var sharpness = await _sharpnessCheck.CheckAsync(capture, cancellationToken);

            if (!cancellationToken.IsCancellationRequested)
            {
                BlurryHint = BlurryCaptureHint.For(capture, sharpness);
            }
        }
        catch (OperationCanceledException)
        {
            // A newer photo or leaving the screen replaced this check.
        }
    }

    private void DismissBlurryHint()
    {
        _sharpnessCancellation?.Cancel();
        _sharpnessCancellation?.Dispose();
        _sharpnessCancellation = null;
        BlurryHint = null;
    }

    /// <summary>Runs one capture operation at a time and refreshes the progress afterwards.</summary>
    private async Task RunBusyAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken)
    {
        var started = Stopwatch.GetTimestamp();
        IsBusy = true;
        ErrorMessage = null;

        try
        {
            await operation(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Capturing failed.");
            ErrorMessage = AppResources.ScanCaptureFailed;
        }
        finally
        {
            await LoadAsync(cancellationToken);
            IsBusy = false;
            _logger.LogDebug("The shutter was locked for {Milliseconds} ms.", (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        }
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            _processing.Prioritize(_target.BookId);

            var book = await _bookRepository.GetAsync(_target.BookId, cancellationToken);
            BookTitle = book?.Title ?? string.Empty;

            var summary = await _captureService.GetSummaryAsync(_target.BookId, RecentCaptureCount, cancellationToken);
            ShowSummary(summary);
            TargetHint = FormatTargetHint();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Loading the scan progress failed.");
        }
    }

    /// <summary>A retake starts in the mode of the capture it replaces; done once per navigation.</summary>
    private async Task ApplyTargetModeAsync(CancellationToken cancellationToken)
    {
        if (_targetModeApplied || _target.Kind != ScanTargetKind.Replace)
        {
            return;
        }

        _targetModeApplied = true;
        var replaced = await _captureRepository.GetAsync(_target.ReplacedCaptureId, cancellationToken);

        if (replaced is not null)
        {
            Mode = replaced.Mode;
        }
    }

    private string? FormatTargetHint()
    {
        return _target.Kind switch
        {
            ScanTargetKind.Insert => string.Format(AppResources.Culture, AppResources.ScanInsertHint, _target.InsertPosition + 1),
            ScanTargetKind.Replace => AppResources.ScanReplaceHint,
            _ => null,
        };
    }

    private void ShowSummary(ScanSummary summary)
    {
        CaptureCount = summary.CaptureCount;
        PageCount = summary.PageCount;
        OnPropertyChanged(nameof(CanEditLast));
        RetakeCommand.NotifyCanExecuteChanged();
        DeleteLastCommand.NotifyCanExecuteChanged();

        RecentCaptures.Clear();

        foreach (var recent in summary.RecentCaptures)
        {
            RecentCaptures.Add(new RecentCaptureItem(recent.Capture.Id, recent.ThumbnailPath, recent.Capture.Position + 1));
        }

        LatestThumbnailPath = RecentCaptures.Count > 0 ? RecentCaptures[^1].ThumbnailPath : null;
    }

    private void OnCameraReadyChanged(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(UpdateCameraState);
    }

    private void OnCameraOrientationChanged(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(UpdateCameraState);
    }

    private void UpdateCameraState()
    {
        IsCameraReady = _camera.IsReady;
        HasFlashUnit = _camera.HasFlashUnit;
        IsSidewaysToScreen = _camera.IsSidewaysToScreen;
    }
}
