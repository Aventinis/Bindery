namespace Bindery.Core.Reading;

/// <summary>An entry of the table of contents pointing at the start of a section.</summary>
/// <param name="Label">What the table of contents calls the section.</param>
/// <param name="SectionIndex">The section's index in the spine.</param>
/// <param name="Depth">How deep the entry is nested: 0 at the top, 1 for a chapter below its part.</param>
public sealed record TocEntry(string Label, int SectionIndex, int Depth = 0);
