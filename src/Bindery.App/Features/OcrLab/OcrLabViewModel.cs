using System.Collections.ObjectModel;
using Bindery.Core.Imaging;
using Bindery.Core.Ocr;
using Bindery.Core.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;

namespace Bindery.App.Features.OcrLab;

/// <summary>
/// Debug-only developer screen of the OCR spike (#4): runs one engine over the prepared samples.
/// Restart the app between engines so the memory peak belongs to a single engine.
/// </summary>
public sealed partial class OcrLabViewModel : ObservableObject
{
    private readonly IReadOnlyList<IOcrEngine> _engines;
    private readonly OcrLabRunner _runner;
    private readonly ILogger<OcrLabViewModel> _logger;

    public OcrLabViewModel(
        IEnumerable<IOcrEngine> engines,
        IPagePreparer preparer,
        IReadingOrder readingOrder,
        IPageRoleClassifier classifier,
        IPageLineExtractor lineExtractor,
        IBookTextComposer composer,
        IChapterSuggester chapterSuggester,
        IContentsReader contentsReader,
        IContentsChapterMatcher contentsMatcher,
        ILogger<OcrLabViewModel> logger)
    {
        _engines = engines.ToList();
        var bookWriter = new OcrLabBookWriter(lineExtractor, contentsReader, composer, chapterSuggester, contentsMatcher);
        _runner = new OcrLabRunner(preparer, readingOrder, classifier, bookWriter);
        _logger = logger;
        EngineNames = _engines.Select(engine => engine.Name).ToList();
        SelectedEngine = EngineNames.FirstOrDefault();
        Log.Add($"Samples: {OcrLabRunner.LabDirectory}/samples/<variant>/*.jpg");
    }

    public IReadOnlyList<string> EngineNames { get; }

    public ObservableCollection<string> Log { get; } = [];

    [ObservableProperty]
    public partial string? SelectedEngine { get; set; }

    [ObservableProperty]
    public partial string Languages { get; set; } = "eng";

    /// <summary>Whether each sample is prepared like a page (#8) before recognition.</summary>
    [ObservableProperty]
    public partial bool PreparePages { get; set; }

    [ObservableProperty]
    public partial bool CropToPage { get; set; } = true;

    [ObservableProperty]
    public partial bool Deskew { get; set; } = true;

    [ObservableProperty]
    public partial bool Grayscale { get; set; } = true;

    /// <summary>Whether the text is rebuilt in reading order from the line positions (#40) instead of the engine's block order.</summary>
    [ObservableProperty]
    public partial bool ArrangeText { get; set; }

    [RelayCommand]
    private async Task RunAsync(CancellationToken cancellationToken)
    {
        var engine = _engines.FirstOrDefault(candidate => candidate.Name == SelectedEngine);

        if (engine is null)
        {
            return;
        }

        var options = new OcrOptions(Languages.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        var progress = new Progress<string>(AddLogLine);
        var preparation = PreparePages
            ? PagePreparationOptions.ForRecognition with { CropToPage = CropToPage, Deskew = Deskew, Grayscale = Grayscale }
            : null;

        try
        {
            await _runner.RunAsync(engine, options, preparation, ArrangeText, progress, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            AddLogLine("Cancelled.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "OCR lab run with {Engine} failed.", engine.Name);
            AddLogLine($"Failed: {exception.GetType().Name}: {exception.Message}");
        }
    }

    [RelayCommand]
    private void Cancel()
    {
        RunCommand.Cancel();
    }

    private void AddLogLine(string line)
    {
        _logger.LogInformation("OCR lab: {Line}", line);
        Log.Insert(0, line);
    }
}
