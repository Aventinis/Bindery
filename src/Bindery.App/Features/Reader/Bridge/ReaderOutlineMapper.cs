using Bindery.Core.Reading;

namespace Bindery.App.Features.Reader.Bridge;

/// <summary>Turns an opened book and the reading settings into the outline the reader page loads.</summary>
internal static class ReaderOutlineMapper
{
    public static ReaderOutlineJson ToJson(ReaderBook book, ReaderSettings settings)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(settings);

        var outline = book.Outline;
        var sections = outline.Sections
            .Select(section => new ReaderSectionJson(
                section.EntryName,
                section.Label,
                section.FirstParagraph,
                section.ParagraphCount,
                section.CharactersBefore,
                section.CharacterCount))
            .ToList();

        return new ReaderOutlineJson(
            outline.Title,
            outline.Language,
            sections,
            outline.CharacterCount,
            new ReaderPositionJson(book.Position.Paragraph, book.Position.Offset),
            ReaderSettingsMapper.ToJson(settings));
    }
}
