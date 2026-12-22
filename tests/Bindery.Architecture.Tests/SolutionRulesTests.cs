using System.Text.Json;
using System.Xml.Linq;

namespace Bindery.Architecture.Tests;

/// <summary>
/// Keeps <c>Bindery.slnx</c> and the CI solution filter <c>eng/Bindery.Libraries.slnf</c> in sync with the
/// projects on disk.
/// </summary>
public sealed class SolutionRulesTests
{
    private const string SolutionFileName = "Bindery.slnx";

    private const string LibrariesFilterPath = "eng/Bindery.Libraries.slnf";

    [Fact]
    public void Solution_ContainsEveryProject()
    {
        var solutionProjects = ReadSolutionProjects();

        Assert.Equal(AllProjectPaths().Order(StringComparer.Ordinal), solutionProjects.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void LibrariesFilter_ContainsEveryProjectExceptTheApp()
    {
        var expected = AllProjectPaths().Where(path => !IsAppProject(path));

        var filterProjects = ReadFilterProjects();

        Assert.Equal(expected.Order(StringComparer.Ordinal), filterProjects.Order(StringComparer.Ordinal));
    }

    private static IEnumerable<string> AllProjectPaths()
    {
        return new[] { RepositoryLayout.SourceDirectory, RepositoryLayout.TestsDirectory }
            .SelectMany(Directory.GetDirectories)
            .SelectMany(projectDirectory => Directory.GetFiles(projectDirectory, "*.csproj"))
            .Select(ToRepositoryPath);
    }

    private static List<string> ReadSolutionProjects()
    {
        var document = XDocument.Load(Path.Combine(RepositoryLayout.Root, SolutionFileName));

        return document
            .Descendants("Project")
            .Select(element => (string?)element.Attribute("Path"))
            .OfType<string>()
            .Select(NormalizeSeparators)
            .ToList();
    }

    private static List<string> ReadFilterProjects()
    {
        using var stream = File.OpenRead(Path.Combine(RepositoryLayout.Root, LibrariesFilterPath));
        using var document = JsonDocument.Parse(stream);

        return document.RootElement
            .GetProperty("solution")
            .GetProperty("projects")
            .EnumerateArray()
            .Select(element => element.GetString())
            .OfType<string>()
            .Select(NormalizeSeparators)
            .ToList();
    }

    private static bool IsAppProject(string path)
    {
        return Path.GetFileNameWithoutExtension(path) == RepositoryLayout.AppProjectName;
    }

    private static string ToRepositoryPath(string absolutePath)
    {
        return NormalizeSeparators(Path.GetRelativePath(RepositoryLayout.Root, absolutePath));
    }

    private static string NormalizeSeparators(string path)
    {
        return path.Replace('\\', '/');
    }
}
