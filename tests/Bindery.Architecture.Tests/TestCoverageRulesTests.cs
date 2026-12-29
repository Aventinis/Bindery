namespace Bindery.Architecture.Tests;

/// <summary>
/// Enforces that every library has its own test project that references it.
/// </summary>
public sealed class TestCoverageRulesTests
{
    public static TheoryData<string> LibraryNames =>
        new(RepositoryLayout.Libraries.Select(project => project.Name));

    [Theory]
    [MemberData(nameof(LibraryNames))]
    public void Library_HasTestProjectReferencingIt(string libraryName)
    {
        var testProjectName = $"{libraryName}.Tests";

        var testProject = RepositoryLayout.TestProjects.SingleOrDefault(project => project.Name == testProjectName);

        Assert.NotNull(testProject);
        Assert.Contains(libraryName, testProject.ProjectReferences);
    }
}
