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
/// </summary>
internal sealed class OcrLabRunner(IPagePreparer preparer, IReadingOrder readingOrder)
{
    private const string ResultsHeader =
        "engine\tvariant\tsample\twidth\theight\tmilliseconds\tvm_rss_kib\tvm_hwm_kib\tconfidence\tcharacters"
        + "\tprepare_milliseconds\tskew_degrees";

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

        foreach (var samplePath in Directory.GetFiles(variantDirectory, "*.jpg").Order(StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();

            var sample = Path.GetFileNameWithoutExtension(samplePath);
            progress.Report($"{run.Name} · {variant} · {sample} …");

            var stopwatch = Stopwatch.StartNew();
            var prepared = run.Preparation is { } preparation
                ? await PrepareAsync(samplePath, preparation, cancellationToken)
                : null;
            var result = await run.Engine.RecognizeAsync(prepared?.Path ?? samplePath, run.Options, cancellationToken);
            stopwatch.Stop();

            var memory = ProcessMemory.Read();
            var text = run.ArrangeText ? readingOrder.Arrange(result) : result.Text;
            var measurement = new Measurement(stopwatch.ElapsedMilliseconds, memory, prepared?.Page);

            await File.WriteAllTextAsync(Path.Combine(outputDirectory, sample + ".txt"), text, cancellationToken);
            await File.WriteAllTextAsync(Path.Combine(outputDirectory, sample + ".lines.tsv"), FormatLines(result), cancellationToken);
            await File.AppendAllTextAsync(
                resultsPath,
                FormatRow(run.Name, variant, sample, result, measurement),
                cancellationToken);

            progress.Report($"{run.Name} · {variant} · {sample}: {stopwatch.ElapsedMilliseconds} ms, "
                + $"peak {memory.PeakResidentKiB / 1024} MiB, {text.Length} chars"
                + (prepared is null ? string.Empty : $", skew {prepared.Page.SkewDegrees:0.00}°"));
        }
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

    /// <summary>Prepares the sample as a single page into one reused file in the cache directory.</summary>
    private async Task<PreparedSample> PrepareAsync(
        string samplePath,
        PagePreparationOptions preparation,
        CancellationToken cancellationToken)
    {
        var path = Path.Combine(FileSystem.CacheDirectory, "ocr-lab-prepared.jpg");
        var request = new PagePreparationRequest(samplePath, PageSide.Single, null, preparation);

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
            page?.SkewDegrees.ToString("0.00", CultureInfo.InvariantCulture) ?? string.Empty) + "\n";
    }

    private sealed record LabRun(
        IOcrEngine Engine,
        string Name,
        OcrOptions Options,
        PagePreparationOptions? Preparation,
        bool ArrangeText);

    private sealed record PreparedSample(string Path, PreparedPage Page);

    private sealed record Measurement(long Milliseconds, ProcessMemory Memory, PreparedPage? Prepared);
}
