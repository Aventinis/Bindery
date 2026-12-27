namespace Bindery.Epub.Reading;

/// <summary>What the package document says: metadata, the reading order and where the navigation is.</summary>
internal sealed record PackageInfo(string Title, string Language, IReadOnlyList<string> Spine, string? NavigationEntry);
