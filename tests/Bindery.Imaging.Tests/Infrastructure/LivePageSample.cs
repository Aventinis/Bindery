using System.Globalization;
using Bindery.Core.Models;
using SkiaSharp;

namespace Bindery.Imaging.Tests.Infrastructure;

/// <summary>
/// A page of a real double-page photo, measured by hand, read from a local <c>pages.tsv</c>. Coordinates are
/// fractions of the upright half page that the preparer sees (split at the fold from <c>gutters.tsv</c>).
/// The photos and the files stay on the developer's machine (book content).
/// </summary>
/// <param name="Path">Absolute path of the photo.</param>
/// <param name="Side">Which half of the photo the page is.</param>
/// <param name="SplitX">The fold at mid height, as a fraction of the upright photo's width.</param>
/// <param name="SlopeDegrees">Slope of the text lines at mid height (positive: rising to the right); null without text lines.</param>
/// <param name="Paper">The paper's corners: top left, top right, bottom right, bottom left.</param>
/// <param name="Text">The outermost points of the text; empty without text.</param>
/// <param name="Note">What is special about the page.</param>
internal sealed record LivePageSample(
    string Path,
    PageSide Side,
    double SplitX,
    double? SlopeDegrees,
    IReadOnlyList<SKPoint> Paper,
    IReadOnlyList<SKPoint> Text,
    string Note)
{
    /// <summary>Name of the file in the samples folder that lists the pages.</summary>
    public const string FileName = "pages.tsv";

    /// <summary>A short name for reports: the photo's last characters and the side.</summary>
    public string Name => $"{System.IO.Path.GetFileNameWithoutExtension(Path)[^4..]}{Side.ToString()[0]}";

    /// <summary>
    /// Reads <see cref="FileName"/> in <paramref name="directory"/>: one tab-separated line per page with the
    /// photo's path relative to the directory, side, slope, paper corners, text points and a note; points are
    /// <c>x,y</c> separated by <c>;</c>, <c>-</c> stands for none. The fold comes from <see cref="LiveGutterSample"/>.
    /// </summary>
    public static IReadOnlyList<LivePageSample> Load(string directory)
    {
        var folds = LiveGutterSample.Load(directory).ToDictionary(sample => sample.Path, sample => sample.FoldX);
        var samples = new List<LivePageSample>();

        foreach (var line in File.ReadLines(System.IO.Path.Combine(directory, FileName)))
        {
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            samples.Add(Parse(directory, line, folds));
        }

        return samples;
    }

    private static LivePageSample Parse(string directory, string line, Dictionary<string, double> folds)
    {
        var fields = line.Split('\t');

        if (fields.Length < 5)
        {
            throw new FormatException($"Expected at least five tab-separated fields: '{line}'.");
        }

        var path = System.IO.Path.Combine(directory, fields[0]);

        return new LivePageSample(
            path,
            Enum.Parse<PageSide>(fields[1], ignoreCase: true),
            folds[path],
            fields[2] == "-" ? null : ParseNumber(fields[2]),
            ParsePoints(fields[3]),
            ParsePoints(fields[4]),
            fields.Length > 5 ? fields[5] : string.Empty);
    }

    private static List<SKPoint> ParsePoints(string value)
    {
        if (value == "-")
        {
            return [];
        }

        return [.. value.Split(';').Select(ParsePoint)];
    }

    private static SKPoint ParsePoint(string value)
    {
        var parts = value.Split(',');

        return new SKPoint((float)ParseNumber(parts[0]), (float)ParseNumber(parts[1]));
    }

    private static double ParseNumber(string value)
    {
        return double.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture);
    }
}
