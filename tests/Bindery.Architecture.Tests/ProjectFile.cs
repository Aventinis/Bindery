using System.Xml.Linq;

namespace Bindery.Architecture.Tests;

/// <summary>
/// The parts of a <c>.csproj</c> file that the architecture rules look at.
/// </summary>
internal sealed record ProjectFile(
    string Name,
    IReadOnlyList<string> ProjectReferences,
    IReadOnlyList<string> PackageReferences,
    bool UsesMaui)
{
    public static ProjectFile Load(string path)
    {
        var document = XDocument.Load(path);

        return new ProjectFile(
            Path.GetFileNameWithoutExtension(path),
            ReadIncludes(document, "ProjectReference").Select(ToProjectName).ToList(),
            ReadIncludes(document, "PackageReference").ToList(),
            ReadUsesMaui(document));
    }

    private static IEnumerable<string> ReadIncludes(XDocument document, string elementName)
    {
        return document
            .Descendants(elementName)
            .Select(element => (string?)element.Attribute("Include"))
            .OfType<string>();
    }

    private static string ToProjectName(string include)
    {
        var normalizedPath = include.Replace('\\', '/');

        return Path.GetFileNameWithoutExtension(normalizedPath);
    }

    private static bool ReadUsesMaui(XDocument document)
    {
        return document
            .Descendants("UseMaui")
            .Any(element => string.Equals(element.Value.Trim(), "true", StringComparison.OrdinalIgnoreCase));
    }
}
