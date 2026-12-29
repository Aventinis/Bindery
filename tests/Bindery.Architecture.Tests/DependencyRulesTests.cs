namespace Bindery.Architecture.Tests;

/// <summary>
/// Enforces the modular dependency rules: libraries only depend on <c>Bindery.Core</c>,
/// Core depends on nothing, and no library depends on MAUI.
/// </summary>
public sealed class DependencyRulesTests
{
    public static TheoryData<string> LibraryNames =>
        new(RepositoryLayout.Libraries.Select(project => project.Name));

    public static TheoryData<string> FeatureLibraryNames =>
        new(RepositoryLayout.FeatureLibraries.Select(project => project.Name));

    [Fact]
    public void Core_HasNoProjectReferences()
    {
        var core = FindSourceProject(RepositoryLayout.CoreProjectName);

        Assert.Empty(core.ProjectReferences);
    }

    [Theory]
    [MemberData(nameof(FeatureLibraryNames))]
    public void FeatureLibrary_ReferencesOnlyCore(string libraryName)
    {
        var library = FindSourceProject(libraryName);

        Assert.All(library.ProjectReferences, reference => Assert.Equal(RepositoryLayout.CoreProjectName, reference));
    }

    [Theory]
    [MemberData(nameof(LibraryNames))]
    public void Library_DoesNotDependOnMaui(string libraryName)
    {
        var library = FindSourceProject(libraryName);

        Assert.False(library.UsesMaui, $"{libraryName} must not set UseMaui.");
        Assert.DoesNotContain(library.PackageReferences, IsMauiPackage);
    }

    [Fact]
    public void NoProject_ReferencesTheApp()
    {
        var allProjects = RepositoryLayout.SourceProjects.Concat(RepositoryLayout.TestProjects);

        Assert.All(allProjects, project => Assert.DoesNotContain(RepositoryLayout.AppProjectName, project.ProjectReferences));
    }

    private static ProjectFile FindSourceProject(string name)
    {
        return RepositoryLayout.SourceProjects.Single(project => project.Name == name);
    }

    private static bool IsMauiPackage(string packageName)
    {
        return packageName.StartsWith("Microsoft.Maui", StringComparison.Ordinal)
            || packageName.StartsWith("CommunityToolkit.Maui", StringComparison.Ordinal);
    }
}
