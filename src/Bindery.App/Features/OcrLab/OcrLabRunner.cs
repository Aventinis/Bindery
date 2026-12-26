using System.Diagnostics;
using System.Globalization;
using System.Text;
using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Core.Ocr;
using Bindery.Core.Text;

namespace Bindery.App.Features.OcrLab;

/// <summary>
/// Runs one OCR engine over every prepared sample and writes the recognized text and a results table.
/// Layout below the app's external files directory: <c>ocr-lab/samples/{variant}/*.jpg</c> as input,
/// <c>ocr-lab/runs/{engine}/{variant}/{sample}.txt</c> and <c>ocr-lab/runs/{engine}/results.tsv</c> as output.
/// With page preparation each sample is first prepared like a single page (#8) and the run is stored under
/// the engine's name plus the steps, e.g. <c>mlkit+crop+deskew</c>; <c>milliseconds</c> then covers
/// preparation and recognition.
/// A variant directory may hold a <c>splits.tsv</c> (<c>file</c>, <c>split_x</c> as a fraction of the upright width):
/// with page preparation, the listed photos are double pages and are recognized as their left and right page
/// (<c>{sample}-left</c>, <c>{sample}-right</c>), like the pipeline does. Every result row carries the role the
/// page would be suggested (#39). With the reading order, every variant also gets the text post-processing of
/// its pages in file order as if they were one book (<see cref="OcrLabBookWriter"/>, #10).
/// </summary>
internal sealed class OcrLabRunner(
    IPagePreparer preparer,
    IReadingOrder readingOrder,
    IPageRoleClassifier classifier,
    OcrLabBookWriter bookWriter)
{
    private const string ResultsHeader =
        "engine\tvariant\tsample\twidth\theight\tmilliseconds\tvm_rss_kib\tvm_hwm_kib\tconfidence\tcharacters"
        + "\tprepare_milliseconds\tskew_degrees\trole";

    private const string SplitsFile = "splits.tsv";

    public static string LabDirectory =>
        Path.Combine(Android.App.Application.Context.GetExternalFilesDir(null)!.AbsolutePath, "ocr-lab");

    public async Task RunAsync(
        IOcrEngine engine,
        OcrOptions options,
        PagePreparationOptions? preparation,
        bool arrangeText,
        IProgress<string> progress,
        CancellationToken cancellationToken)
    {
        var samplesDirectory = Path.Combine(LabDirectory, "samples");

        if (!Directory.Exists(samplesDirectory))
        {
            progress.Report($"No samples found in {samplesDirectory}.");
            return;
        }

        var runName = engine.Name + StepSuffix(preparation) + (arrangeText ? "+order" : string.Empty);
        var run = new LabRun(engine, runName, options, preparation, arrangeText);
        var runDirectory = Path.Combine(LabDirectory, "runs", runName);
        Directory.CreateDirectory(runDirectory);

        var resultsPath = Path.Combine(runDirectory, "results.tsv");
        await File.WriteAllTextAsync(resultsPath, ResultsHeader + "\n", cancellationToken);

        // Memory of the app before the engine touched a single page, to separate engine cost from app cost.
        var baseline = ProcessMemory.Read();
        await File.WriteAllTextAsync(
            Path.Combine(runDirectory, "baseline.tsv"),
            $"vm_rss_kib\tvm_hwm_kib\n{baseline.ResidentKiB}\t{baseline.PeakResidentKiB}\n",
            cancellationToken);
        progress.Report($"Baseline: {baseline.ResidentKiB / 1024} MiB resident, peak {baseline.PeakResidentKiB / 1024} MiB");

        foreach (var variantDirectory in Directory.GetDirectories(samplesDirectory).Order(StringComparer.Ordinal))
        {
            await RunVariantAsync(run, variantDirectory, runDirectory, resultsPath, progress, cancellationToken);
        }

        progress.Report($"Done. Results: {resultsPath}");
    }

    private async Task RunVariantAsync(
        LabRun run,
        string variantDirectory,
        string runDirectory,
        string resultsPath,
        IProgress<string> progress,
        CancellationToken cancellationToken)
    {
        var variant = Path.GetFileName(variantDirectory);
        var outputDirectory = Path.Combine(runDirectory, variant);
        Directory.CreateDirectory(outputDirectory);

        var splits = await ReadSplitsAsync(variantDirectory, cancellationToken);
        var book = bookWriter.NewBook();

        foreach (var samplePath in Directory.GetFiles(variantDirectory, "*.jpg").Order(StringComparer.Ordinal))
        {
            foreach (var page in PagesOf(samplePath, run.Preparation is null ? null : splits))
            {
                cancellationToken.ThrowIfCancellationRequested();
                await RunPageAsync(run, variant, page, outputDirectory, resultsPath, book, progress, cancellationToken);
            }
        }

        if (run.ArrangeText)
        {
            await bookWriter.WriteAsync(book, outputDirectory, cancellationToken);
            progress.Report($"{run.Name} · {variant}: book.txt from {book.Count} text pages");
        }
    }

    private async Task RunPageAsync(
        LabRun run,
        string variant,
        LabPage page,
        string outputDirectory,
        string resultsPath,
        OcrLabBook book,
        IProgress<string> progress,
        CancellationToken cancellationToken)
    {
        progress.Report($"{run.Name} · {variant} · {page.Name} …");

        var stopwatch = Stopwatch.StartNew();
        var prepared = run.Preparation is { } preparation
            ? await PrepareAsync(page, preparation, cancellationToken)
            : null;
        var result = await run.Engine.RecognizeAsync(prepared?.Path ?? page.SamplePath, run.Options, cancellationToken);
        stopwatch.Stop();

        var memory = ProcessMemory.Read();
        var text = run.ArrangeText ? readingOrder.Arrange(result) : result.Text;
        var role = classifier.Suggest(result);

        if (role.IsBookText())
        {
            book.Add(page.Name, result);
        }
        var measurement = new Measurement(stopwatch.ElapsedMilliseconds, memory, prepared?.Page, role);

        await File.WriteAllTextAsync(Path.Combine(outputDirectory, page.Name + ".txt"), text, cancellationToken);
        await File.WriteAllTextAsync(Path.Combine(outputDirectory, page.Name + ".lines.tsv"), FormatLines(result), cancellationToken);
        await File.AppendAllTextAsync(
            resultsPath,
            FormatRow(run.Name, variant, page.Name, result, measurement),
            cancellationToken);

        progress.Report($"{run.Name} · {variant} · {page.Name}: {stopwatch.ElapsedMilliseconds} ms, "
            + $"peak {memory.PeakResidentKiB / 1024} MiB, {text.Length} chars, {role}"
            + (prepared is null ? string.Empty : $", skew {prepared.Page.SkewDegrees:0.00}°"));
    }

    /// <summary>The split lines of the double pages in a variant, by file name; empty without <c>splits.tsv</c>.</summary>
    private static async Task<Dictionary<string, double>> ReadSplitsAsync(string variantDirectory, CancellationToken cancellationToken)
    {
        var path = Path.Combine(variantDirectory, SplitsFile);
        var splits = new Dictionary<string, double>(StringComparer.Ordinal);

        if (!File.Exists(path))
        {
            return splits;
        }

        foreach (var line in (await File.ReadAllLinesAsync(path, cancellationToken)).Skip(1))
        {
            var fields = line.Split('\t');

            if (fields.Length >= 2 && double.TryParse(fields[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var splitX))
            {
                splits[fields[0]] = splitX;
            }
        }

        return splits;
    }

    /// <summary>The pages of a sample: its left and right page if it is a listed double page, else the whole photo.</summary>
    private static IEnumerable<LabPage> PagesOf(string samplePath, Dictionary<string, double>? splits)
    {
        var sample = Path.GetFileNameWithoutExtension(samplePath);

        if (splits is null || !splits.TryGetValue(Path.GetFileName(samplePath), out var splitX))
        {
            return [new LabPage(samplePath, sample, PageSide.Single, null)];
        }

        return
        [
            new LabPage(samplePath, sample + "-left", PageSide.Left, splitX),
            new LabPage(samplePath, sample + "-right", PageSide.Right, splitX),
        ];
    }

    /// <summary>
    /// The recognized lines with their block, rectangle and word rectangles (<c>left,top,width,height</c>
    /// separated by <c>;</c>), to study the layout (#40). Stays on the device like the recognized text.
    /// </summary>
    private static string FormatLines(OcrResult result)
    {
        var builder = new StringBuilder("block\tleft\ttop\twidth\theight\twords\ttext\n");

        for (var index = 0; index < result.Blocks.Count; index++)
        {
            foreach (var line in result.Blocks[index].Lines)
            {
                var box = line.Bounds;
                var words = string.Join(';', line.Words.Select(word => FormatBox(word.Bounds)));
                builder.Append(CultureInfo.InvariantCulture, $"{index}\t{box.Left}\t{box.Top}\t{box.Width}\t{box.Height}\t{words}\t{line.Text}\n");
            }
        }

        return builder.ToString();
    }

    private static string FormatBox(OcrBoundingBox box)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{box.Left},{box.Top},{box.Width},{box.Height}");
    }

    private static string StepSuffix(PagePreparationOptions? preparation)
    {
        if (preparation is null)
        {
            return string.Empty;
        }

        var suffix = (preparation.CropToPage ? "+crop" : string.Empty)
            + (preparation.Deskew ? "+deskew" : string.Empty)
            + (preparation.Grayscale ? "+gray" : string.Empty);

        return suffix.Length == 0 ? "+resize" : suffix;
    }

    /// <summary>Prepares the page of the sample into one reused file in the cache directory.</summary>
    private async Task<PreparedSample> PrepareAsync(
        LabPage labPage,
        PagePreparationOptions preparation,
        CancellationToken cancellationToken)
    {
        var path = Path.Combine(FileSystem.CacheDirectory, "ocr-lab-prepared.jpg");
        var request = new PagePreparationRequest(labPage.SamplePath, labPage.Side, labPage.SplitX, preparation);

        await using var output = File.Create(path);
        var page = await preparer.PrepareAsync(request, output, cancellationToken);

        return new PreparedSample(path, page);
    }

    private static string FormatRow(string engine, string variant, string sample, OcrResult result, Measurement measurement)
    {
        var confidence = result.AverageWordConfidence?.ToString("0.000", CultureInfo.InvariantCulture) ?? string.Empty;
        var page = measurement.Prepared;

        return string.Join(
            '\t',
            engine,
            variant,
            sample,
            result.ImageWidth.ToString(CultureInfo.InvariantCulture),
            result.ImageHeight.ToString(CultureInfo.InvariantCulture),
            measurement.Milliseconds.ToString(CultureInfo.InvariantCulture),
            measurement.Memory.ResidentKiB.ToString(CultureInfo.InvariantCulture),
            measurement.Memory.PeakResidentKiB.ToString(CultureInfo.InvariantCulture),
            confidence,
            result.Text.Length.ToString(CultureInfo.InvariantCulture),
            page?.Milliseconds.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
            page?.SkewDegrees.ToString("0.00", CultureInfo.InvariantCulture) ?? string.Empty,
            measurement.Role.ToString()) + "\n";
    }

    private sealed record LabRun(
        IOcrEngine Engine,
        string Name,
        OcrOptions Options,
        PagePreparationOptions? Preparation,
        bool ArrangeText);

    private sealed record PreparedSample(string Path, PreparedPage Page);

    private sealed record LabPage(string SamplePath, string Name, PageSide Side, double? SplitX);

    private sealed record Measurement(long Milliseconds, ProcessMemory Memory, PreparedPage? Prepared, PageRole Role);
}
