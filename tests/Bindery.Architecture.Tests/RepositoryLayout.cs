namespace Bindery.Architecture.Tests;

/// <summary>
/// Locates the repository and the projects in it.
/// </summary>
internal static class RepositoryLayout
{
    public const string CoreProjectName = "Bindery.Core";

    public const string AppProjectName = "Bindery.App";

    private const string SolutionFileName = "Bindery.slnx";

    public static string Root { get; } = FindRoot();

    public static string SourceDirectory => Path.Combine(Root, "src");

    public static string TestsDirectory => Path.Combine(Root, "tests");

    /// <summary>
    /// All projects under <c>src/</c>.
    /// </summary>
    public static IReadOnlyList<ProjectFile> SourceProjects { get; } = LoadProjects(SourceDirectory);

    /// <summary>
    /// All projects under <c>tests/</c>.
    /// </summary>
    public static IReadOnlyList<ProjectFile> TestProjects { get; } = LoadProjects(TestsDirectory);

    /// <summary>
    /// All projects under <c>src/</c> except the MAUI app, including <c>Bindery.Core</c>.
    /// </summary>
    public static IEnumerable<ProjectFile> Libraries =>
        SourceProjects.Where(project => project.Name != AppProjectName);

    /// <summary>
    /// All libraries except <c>Bindery.Core</c>.
    /// </summary>
    public static IEnumerable<ProjectFile> FeatureLibraries =>
        Libraries.Where(project => project.Name != CoreProjectName);

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, SolutionFileName)))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException($"Could not find {SolutionFileName} above {AppContext.BaseDirectory}.");
    }

    private static List<ProjectFile> LoadProjects(string directory)
    {
        return Directory
            .GetDirectories(directory)
            .SelectMany(projectDirectory => Directory.GetFiles(projectDirectory, "*.csproj"))
            .Select(ProjectFile.Load)
            .OrderBy(project => project.Name, StringComparer.Ordinal)
            .ToList();
    }
}
