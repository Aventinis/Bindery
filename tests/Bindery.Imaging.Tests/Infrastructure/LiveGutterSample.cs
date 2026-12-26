using System.Globalization;

namespace Bindery.Imaging.Tests.Infrastructure;

/// <summary>
/// A real double-page photo with its fold measured by hand, read from a local <c>gutters.tsv</c>. The photos
/// and the file stay on the developer's machine (book content), see <c>tools/ocr_benchmark/README.md</c>.
/// </summary>
/// <param name="Path">Absolute path of the photo.</param>
/// <param name="FoldX">The fold at mid height, as a fraction of the upright photo's width.</param>
/// <param name="GapLeft">Where the text of the left page ends (a split left of it cuts text).</param>
/// <param name="GapRight">Where the text of the right page starts (a split right of it cuts text).</param>
/// <param name="Note">What is special about the photo.</param>
internal sealed record LiveGutterSample(string Path, double FoldX, double GapLeft, double GapRight, string Note)
{
    /// <summary>Name of the file in the samples folder that lists the photos.</summary>
    public const string FileName = "gutters.tsv";

    /// <summary>
    /// Reads <see cref="FileName"/> in <paramref name="directory"/>: one tab-separated line per photo with its
    /// path relative to the directory, fold, gap left, gap right and an optional note; lines starting with
    /// <c>#</c> are comments.
    /// </summary>
    public static IReadOnlyList<LiveGutterSample> Load(string directory)
    {
        var samples = new List<LiveGutterSample>();

        foreach (var line in File.ReadLines(System.IO.Path.Combine(directory, FileName)))
        {
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            samples.Add(Parse(directory, line));
        }

        return samples;
    }

    private static LiveGutterSample Parse(string directory, string line)
    {
        var fields = line.Split('\t');

        if (fields.Length < 4)
        {
            throw new FormatException($"Expected at least four tab-separated fields: '{line}'.");
        }

        return new LiveGutterSample(
            System.IO.Path.Combine(directory, fields[0]),
            ParseFraction(fields[1]),
            ParseFraction(fields[2]),
            ParseFraction(fields[3]),
            fields.Length > 4 ? fields[4] : string.Empty);
    }

    private static double ParseFraction(string value)
    {
        return double.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture);
    }
}
