namespace Bindery.App.Features.Reader.Bridge;

/// <summary>The book as the reader page loads it from <c>book/outline.json</c>.</summary>
internal sealed record ReaderOutlineJson(
    string Title,
    string Language,
    IReadOnlyList<ReaderSectionJson> Sections,
    long CharacterCount,
    ReaderPositionJson Position);
