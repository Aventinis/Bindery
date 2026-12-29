using Bindery.App.Resources.Strings;
using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Core.Scanning;
using Bindery.Core.Splitting;
using Bindery.Core.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;

namespace Bindery.App.Features.Split;

/// <summary>
/// State of the split line editor: one double-page capture at a time with its split line, which the user
/// can move, detect again or save, and the neighbouring double pages to step through. A moved line is
/// saved when stepping to another capture or leaving the editor.
/// </summary>
public sealed partial class SplitViewModel(
    ICaptureService captureService,
    IPageSplitService splitService,
    IThumbnailRenderer previewRenderer,
    IBookFileStore files,
    ILogger<SplitViewModel> logger) : ObservableObject, IQueryAttributable
{
    /// <summary>Query parameter carrying the id of the book.</summary>
    public const string BookIdParameter = "bookId";

    /// <summary>Query parameter carrying the id of the capture to start with.</summary>
    public const string CaptureIdParameter = "captureId";

    /// <summary>Longer edge of the preview image; enough to place the line precisely on a phone screen.</summary>
    private const int PreviewMaxEdge = 1600;

    /// <summary>The line stays this far from the image edges, so both pages keep some width.</summary>
    private const double EdgeMargin = 0.02;

    /// <summary>Smaller moves than this are no change worth saving.</summary>
    private const double ChangeThreshold = 0.0005;

    private IReadOnlyList<ScanCapture> _doublePages = [];
    private int _index = -1;
    private Guid _startCaptureId;
    private CaptureSplit? _savedSplit;

    public Guid BookId { get; private set; }

    [ObservableProperty]
    public partial string? PreviewPath { get; private set; }

    /// <summary>Width divided by height of the preview; 0 until it is loaded.</summary>
    [ObservableProperty]
    public partial double ImageAspect { get; private set; }

    /// <summary>Position of the line as a fraction of the image width.</summary>
    [ObservableProperty]
    public partial double SplitX { get; private set; } = 0.5;

    [ObservableProperty]
    public partial string PositionText { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string SourceText { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsUncertain { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanGoPrevious), nameof(CanGoNext), nameof(CanEdit))]
    [NotifyCanExecuteChangedFor(nameof(PreviousCommand), nameof(NextCommand), nameof(SaveCommand), nameof(RedetectCommand))]
    public partial bool IsBusy { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string? ErrorMessage { get; private set; }

    public bool HasError => ErrorMessage is not null;

    public bool CanGoPrevious => !IsBusy && _index > 0;

    public bool CanGoNext => !IsBusy && _index >= 0 && _index < _doublePages.Count - 1;

    public bool CanEdit => !IsBusy && _savedSplit is not null;

    private bool IsDirty => _savedSplit is not null && Math.Abs(SplitX - _savedSplit.SplitX) > ChangeThreshold;

    private ScanCapture? Current => _index >= 0 && _index < _doublePages.Count ? _doublePages[_index] : null;

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(BookIdParameter, out var book) && Guid.TryParse(book?.ToString(), out var bookId))
        {
            BookId = bookId;
        }

        if (query.TryGetValue(CaptureIdParameter, out var capture) && Guid.TryParse(capture?.ToString(), out var captureId))
        {
            _startCaptureId = captureId;
        }
    }

    /// <summary>Moves the line to a position given as a fraction of the image width.</summary>
    public void MoveLine(double splitX)
    {
        if (!CanEdit || double.IsNaN(splitX))
        {
            return;
        }

        SplitX = Math.Clamp(splitX, EdgeMargin, 1 - EdgeMargin);
    }

    /// <summary>Saves a moved line and removes the preview; called when the editor is left.</summary>
    public async Task LeaveAsync()
    {
        await RunAsync(SaveIfDirtyAsync);
        DeletePreview();
    }

    [RelayCommand]
    private Task LoadAsync()
    {
        return RunAsync(LoadDoublePagesAsync);
    }

    [RelayCommand(CanExecute = nameof(CanGoPrevious))]
    private Task PreviousAsync()
    {
        return RunAsync(cancellationToken => StepAsync(-1, cancellationToken));
    }

    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private Task NextAsync()
    {
        return RunAsync(cancellationToken => StepAsync(1, cancellationToken));
    }

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private Task SaveAsync()
    {
        return RunAsync(SaveCurrentAsync);
    }

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private Task RedetectAsync()
    {
        return RunAsync(RedetectCurrentAsync);
    }

    private async Task LoadDoublePagesAsync(CancellationToken cancellationToken)
    {
        var captures = await captureService.GetCapturesAsync(BookId, cancellationToken);
        _doublePages = [.. captures.Select(item => item.Capture).Where(capture => capture.Mode == CaptureMode.DoublePage)];

        var start = _doublePages.Select(capture => capture.Id).ToList().IndexOf(_startCaptureId);
        await ShowAsync(Math.Max(0, start), cancellationToken);
    }

    private async Task StepAsync(int direction, CancellationToken cancellationToken)
    {
        await SaveIfDirtyAsync(cancellationToken);
        await ShowAsync(_index + direction, cancellationToken);
    }

    private async Task ShowAsync(int index, CancellationToken cancellationToken)
    {
        if (index < 0 || index >= _doublePages.Count)
        {
            return;
        }

        DeletePreview();
        _index = index;
        _savedSplit = null;

        var capture = _doublePages[index];
        var split = await splitService.EnsurePagesAsync(capture, cancellationToken);
        var (previewPath, size) = await RenderPreviewAsync(capture, cancellationToken);

        ImageAspect = (double)size.Width / size.Height;
        PreviewPath = previewPath;
        PositionText = string.Format(
            AppResources.Culture,
            AppResources.SplitPositionFormat,
            capture.Position + 1,
            index + 1,
            _doublePages.Count);
        Apply(split);
    }

    private async Task<(string Path, PixelSize Size)> RenderPreviewAsync(ScanCapture capture, CancellationToken cancellationToken)
    {
        var source = files.FindFile(capture.BookId, BookFileKind.Capture, capture.Id)
            ?? throw new FileNotFoundException($"The image of capture {capture.Id} is missing.");
        var path = Path.Combine(FileSystem.CacheDirectory, $"split-preview-{capture.Id:N}.jpg");

        await using var preview = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
        var size = await previewRenderer.RenderAsync(source, preview, PreviewMaxEdge, cancellationToken);

        return (path, size);
    }

    private async Task SaveIfDirtyAsync(CancellationToken cancellationToken)
    {
        if (IsDirty)
        {
            await SaveCurrentAsync(cancellationToken);
        }
    }

    private async Task SaveCurrentAsync(CancellationToken cancellationToken)
    {
        if (Current is { } capture)
        {
            Apply(await splitService.SetManualSplitAsync(capture.Id, SplitX, cancellationToken));
        }
    }

    private async Task RedetectCurrentAsync(CancellationToken cancellationToken)
    {
        if (Current is { } capture)
        {
            Apply(await splitService.RedetectAsync(capture.Id, cancellationToken));
        }
    }

    private void Apply(CaptureSplit? split)
    {
        _savedSplit = split;
        SplitX = split?.SplitX ?? 0.5;
        IsUncertain = split?.IsUncertain ?? false;
        SourceText = split switch
        {
            null => string.Empty,
            { Source: SplitSource.Manual } => AppResources.SplitSourceManual,
            { IsUncertain: true } => AppResources.SplitSourceUncertain,
            _ => AppResources.SplitSourceDetected,
        };

        OnPropertyChanged(nameof(CanEdit));
        SaveCommand.NotifyCanExecuteChanged();
        RedetectCommand.NotifyCanExecuteChanged();
    }

    private void DeletePreview()
    {
        if (PreviewPath is not { } path)
        {
            return;
        }

        PreviewPath = null;

        try
        {
            File.Delete(path);
        }
        catch (IOException exception)
        {
            logger.LogWarning(exception, "Deleting the split preview failed.");
        }
    }

    private async Task RunAsync(Func<CancellationToken, Task> operation)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = null;

        try
        {
            await operation(CancellationToken.None);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Loading or saving the split line failed.");
            ErrorMessage = AppResources.SplitFailed;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
