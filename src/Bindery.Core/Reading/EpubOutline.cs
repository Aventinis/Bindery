namespace Bindery.Core.Reading;

/// <summary>
/// The structure of an e-book file as the reader needs it: its sections in reading order with how many
/// paragraphs and characters each holds, and the table of contents.
/// </summary>
/// <param name="Title">Title from the package metadata.</param>
/// <param name="Language">Language tag from the package metadata.</param>
/// <param name="Sections">Content documents in reading order (the spine), the cover page included.</param>
/// <param name="Contents">Table of contents.</param>
public sealed record EpubOutline(
    string Title,
    string Language,
    IReadOnlyList<EpubSectionInfo> Sections,
    IReadOnlyList<TocEntry> Contents)
{
    /// <summary>Paragraphs (headings included) of the whole book.</summary>
    public int ParagraphCount => Sections.Count == 0 ? 0 : Sections[^1].FirstParagraph + Sections[^1].ParagraphCount;

    /// <summary>Characters of the paragraphs of the whole book.</summary>
    public long CharacterCount => Sections.Count == 0 ? 0 : Sections[^1].CharactersBefore + Sections[^1].CharacterCount;

    /// <summary>The section that holds the paragraph, or the last section for a paragraph past the end.</summary>
    public int SectionOf(int paragraph)
    {
        for (var index = Sections.Count - 1; index >= 0; index--)
        {
            if (Sections[index].FirstParagraph <= paragraph && Sections[index].ParagraphCount > 0)
            {
                return index;
            }
        }

        return 0;
    }
}
