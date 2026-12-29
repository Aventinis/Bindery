namespace Bindery.Architecture.Tests;

/// <summary>
/// Enforces the 800-line limit for code files (CLAUDE.md, rule 3).
/// A file may exceed it only if one of its first lines contains <see cref="JustificationMarker"/>
/// followed by the reason.
/// </summary>
public sealed class LineLimitRulesTests
{
    private const int MaxLines = 800;

    private const string JustificationMarker = "line-limit-justification:";

    private const int JustificationSearchLines = 5;

    private static readonly string[] _codeExtensions = [".cs", ".xaml", ".ts", ".js", ".py", ".rs"];

    private static readonly string[] _scannedDirectories = ["src", "tests", "tools"];

    private static readonly string[] _excludedDirectoryNames = ["bin", "obj", "node_modules"];

    [Fact]
    public void CodeFiles_StayWithinLineLimitOrAreJustified()
    {
        var violations = EnumerateCodeFiles()
            .Where(IsOverLimitWithoutJustification)
            .Select(path => Path.GetRelativePath(RepositoryLayout.Root, path))
            .ToList();

        Assert.True(
            violations.Count == 0,
            $"Files over {MaxLines} lines without '{JustificationMarker}': {string.Join(", ", violations)}");
    }

    private static IEnumerable<string> EnumerateCodeFiles()
    {
        return _scannedDirectories
            .Select(directory => Path.Combine(RepositoryLayout.Root, directory))
            .Where(Directory.Exists)
            .SelectMany(directory => Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories))
            .Where(IsCodeFile)
            .Where(path => !IsExcluded(path));
    }

    private static bool IsCodeFile(string path)
    {
        return _codeExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase)
            && !path.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsExcluded(string path)
    {
        var relativePath = Path.GetRelativePath(RepositoryLayout.Root, path);
        var segments = relativePath.Split(Path.DirectorySeparatorChar);

        return segments.Any(segment => _excludedDirectoryNames.Contains(segment, StringComparer.OrdinalIgnoreCase));
    }

    private static bool IsOverLimitWithoutJustification(string path)
    {
        var lines = File.ReadAllLines(path);

        if (lines.Length <= MaxLines)
        {
            return false;
        }

        return !lines
            .Take(JustificationSearchLines)
            .Any(line => line.Contains(JustificationMarker, StringComparison.Ordinal));
    }
}
