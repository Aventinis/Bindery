using System.Diagnostics;
using System.Globalization;
using Bindery.Core.Ocr;

namespace Bindery.App.Features.OcrLab;

/// <summary>
/// Runs one OCR engine over every prepared sample and writes the recognized text and a results table.
/// Layout below the app's external files directory: <c>ocr-lab/samples/{variant}/*.jpg</c> as input,
/// <c>ocr-lab/runs/{engine}/{variant}/{sample}.txt</c> and <c>ocr-lab/runs/{engine}/results.tsv</c> as output.
/// </summary>
internal sealed class OcrLabRunner
{
    private const string ResultsHeader =
        "engine\tvariant\tsample\twidth\theight\tmilliseconds\tvm_rss_kib\tvm_hwm_kib\tconfidence\tcharacters";

    public static string LabDirectory =>
        Path.Combine(Android.App.Application.Context.GetExternalFilesDir(null)!.AbsolutePath, "ocr-lab");

    public async Task RunAsync(IOcrEngine engine, OcrOptions options, IProgress<string> progress, CancellationToken cancellationToken)
    {
        var samplesDirectory = Path.Combine(LabDirectory, "samples");

        if (!Directory.Exists(samplesDirectory))
        {
            progress.Report($"No samples found in {samplesDirectory}.");
            return;
        }

        var runDirectory = Path.Combine(LabDirectory, "runs", engine.Name);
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
            await RunVariantAsync(engine, options, variantDirectory, runDirectory, resultsPath, progress, cancellationToken);
        }

        progress.Report($"Done. Results: {resultsPath}");
    }

    private static async Task RunVariantAsync(
        IOcrEngine engine,
        OcrOptions options,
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
            progress.Report($"{engine.Name} · {variant} · {sample} …");

            var stopwatch = Stopwatch.StartNew();
            var result = await engine.RecognizeAsync(samplePath, options, cancellationToken);
            stopwatch.Stop();

            var memory = ProcessMemory.Read();
            var text = result.Text;

            await File.WriteAllTextAsync(Path.Combine(outputDirectory, sample + ".txt"), text, cancellationToken);
            await File.AppendAllTextAsync(
                resultsPath,
                FormatRow(engine.Name, variant, sample, result, stopwatch.ElapsedMilliseconds, memory, text.Length),
                cancellationToken);

            progress.Report($"{engine.Name} · {variant} · {sample}: {stopwatch.ElapsedMilliseconds} ms, "
                + $"peak {memory.PeakResidentKiB / 1024} MiB, {text.Length} chars");
        }
    }

    private static string FormatRow(
        string engine,
        string variant,
        string sample,
        OcrResult result,
        long milliseconds,
        ProcessMemory memory,
        int characters)
    {
        var confidence = result.AverageWordConfidence?.ToString("0.000", CultureInfo.InvariantCulture) ?? string.Empty;

        return string.Join(
            '\t',
            engine,
            variant,
            sample,
            result.ImageWidth.ToString(CultureInfo.InvariantCulture),
            result.ImageHeight.ToString(CultureInfo.InvariantCulture),
            milliseconds.ToString(CultureInfo.InvariantCulture),
            memory.ResidentKiB.ToString(CultureInfo.InvariantCulture),
            memory.PeakResidentKiB.ToString(CultureInfo.InvariantCulture),
            confidence,
            characters.ToString(CultureInfo.InvariantCulture)) + "\n";
    }
}
