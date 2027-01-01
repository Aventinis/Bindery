using Bindery.Core.Text;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>Remembers the sections and the language it was given and marks each section title as typeset.</summary>
internal sealed class RecordingQuotationTypesetter : IQuotationTypesetter
{
    public IReadOnlyList<ChapterText>? Sections { get; private set; }

    public string? Language { get; private set; }

    public IReadOnlyList<ChapterText> Typeset(IReadOnlyList<ChapterText> sections, string? language)
    {
        Sections = sections;
        Language = language;

        return [.. sections.Select(section => section with { Title = $"typeset {section.Title}" })];
    }
}
