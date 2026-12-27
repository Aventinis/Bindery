namespace Bindery.Core.Reading;

/// <summary>An entry of the table of contents pointing at the start of a section.</summary>
public sealed record TocEntry(string Label, int SectionIndex);
