using System.Collections.ObjectModel;
using Bindery.App.Resources.Strings;
using Bindery.Core.Models;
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
    /// <summary>Query parameter carrying the id of the book to scan.</summary>
    public const string BookIdParameter = "bookId";

    private const int RecentCaptureCount = 10;

    private readonly IScanCamera _camera;
    private readonly ICaptureService _captureService;
    private readonly IBookRepository _bookRepository;
    private readonly ILogger<ScanViewModel> _logger;
    private Guid _bookId;

    public ScanViewModel(
        IScanCamera camera,
        ICaptureService captureService,
        IBookRepository bookRepository,
        ILogger<ScanViewModel> logger)
    {
        _camera = camera;
        _captureService = captureService;
        _bookRepository = bookRepository;
        _logger = logger;
    }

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
    [NotifyPropertyChangedFor(nameof(ModeText))]
    public partial CaptureMode Mode { get; private set; } = CaptureMode.DoublePage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TorchText))]
    public partial bool IsTorchOn { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FlashText))]
    public partial ScanFlashMode FlashMode { get; private set; } = ScanFlashMode.Off;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanCapture), nameof(CanEditLast))]
    [NotifyCanExecuteChangedFor(nameof(CaptureCommand), nameof(RetakeCommand), nameof(DeleteLastCommand))]
    public partial bool IsCameraReady { get; private set; }

    [ObservableProperty]
    public partial bool HasFlashUnit { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanCapture), nameof(CanEditLast))]
    [NotifyCanExecuteChangedFor(nameof(CaptureCommand), nameof(RetakeCommand), nameof(DeleteLastCommand))]
    public partial bool IsBusy { get; private set; }

    [ObservableProperty]
    public partial bool IsPermissionDenied { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string? ErrorMessage { get; private set; }

    public bool HasError => ErrorMessage is not null;

    public string CounterText => string.Format(AppResources.Culture, AppResources.ScanCounterFormat, CaptureCount, PageCount);

    public string ModeText => Mode == CaptureMode.DoublePage ? AppResources.ScanModeDouble : AppResources.ScanModeSingle;

    public string TorchText => IsTorchOn ? AppResources.ScanTorchOn : AppResources.ScanTorchOff;

    public string FlashText => FlashMode switch
    {
        ScanFlashMode.Auto => AppResources.ScanFlashAuto,
        ScanFlashMode.On => AppResources.ScanFlashOn,
        _ => AppResources.ScanFlashOff,
    };

    public bool CanCapture => IsCameraReady && !IsBusy;

    public bool CanEditLast => !IsBusy && CaptureCount > 0;

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(BookIdParameter, out var value) && Guid.TryParse(value?.ToString(), out var bookId))
        {
            _bookId = bookId;
        }
    }

    /// <summary>Asks for the camera permission, opens the camera and loads the book's progress.</summary>
    [RelayCommand]
    private async Task AppearAsync(CancellationToken cancellationToken)
    {
        ErrorMessage = null;

        // Subscribed only while the screen is shown: the camera is a singleton and would otherwise keep
        // every view model alive.
        _camera.ReadyChanged -= OnCameraReadyChanged;
        _camera.ReadyChanged += OnCameraReadyChanged;
        await LoadAsync(cancellationToken);

        var status = await Permissions.RequestAsync<Permissions.Camera>();
        IsPermissionDenied = status != PermissionStatus.Granted;

        if (IsPermissionDenied)
        {
            return;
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

    /// <summary>Releases the camera when the screen is left.</summary>
    public void Disappear()
    {
        _camera.ReadyChanged -= OnCameraReadyChanged;
        _camera.Stop();
        IsCameraReady = false;
        IsTorchOn = false;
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
        return CanCapture && CaptureCount > 0;
    }

    private async Task TakePhotoAsync(CancellationToken cancellationToken)
    {
        await _captureService.CaptureAsync(_bookId, Mode, cancellationToken);
    }

    private async Task ReplaceLastAsync(CancellationToken cancellationToken)
    {
        await _captureService.DeleteLastCaptureAsync(_bookId, cancellationToken);
        await _captureService.CaptureAsync(_bookId, Mode, cancellationToken);
    }

    private async Task RemoveLastAsync(CancellationToken cancellationToken)
    {
        await _captureService.DeleteLastCaptureAsync(_bookId, cancellationToken);
    }

    /// <summary>Runs one capture operation at a time and refreshes the progress afterwards.</summary>
    private async Task RunBusyAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken)
    {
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
        }
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            var book = await _bookRepository.GetAsync(_bookId, cancellationToken);
            BookTitle = book?.Title ?? string.Empty;

            var summary = await _captureService.GetSummaryAsync(_bookId, RecentCaptureCount, cancellationToken);
            ShowSummary(summary);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Loading the scan progress failed.");
        }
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
    }

    private void OnCameraReadyChanged(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(UpdateCameraState);
    }

    private void UpdateCameraState()
    {
        IsCameraReady = _camera.IsReady;
        HasFlashUnit = _camera.HasFlashUnit;
    }
}
