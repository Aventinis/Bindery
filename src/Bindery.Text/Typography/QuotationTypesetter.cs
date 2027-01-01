using Bindery.Core.Text;
using Bindery.Text.PostProcessing;

namespace Bindery.Text.Typography;

/// <inheritdoc cref="IQuotationTypesetter"/>
/// <remarks>
/// The convention comes from the book's own marks (<see cref="QuotationStyle"/>), else from its language
/// (<see cref="TypographicConventions"/>); <see cref="StraightMarks"/> replaces the marks. Pictures are left alone.
/// </remarks>
internal sealed class QuotationTypesetter : IQuotationTypesetter
{
    public IReadOnlyList<ChapterText> Typeset(IReadOnlyList<ChapterText> sections, string? language)
    {
        ArgumentNullException.ThrowIfNull(sections);

        var style = QuotationStyle.Of(sections
            .SelectMany(section => section.Paragraphs)
            .Where(paragraph => paragraph.Kind == TextParagraphKind.Paragraph)
            .Select(paragraph => paragraph.Text));
        var convention = TypographicConventions.For(style, language);

        return [.. sections.Select(section => Typeset(section, convention))];
    }

    private static ChapterText Typeset(ChapterText section, TypographicConvention convention)
    {
        var title = section.Title is null ? null : StraightMarks.Typeset(section.Title, convention);
        var paragraphs = section.Paragraphs
            .Select(paragraph => Typeset(paragraph, convention))
            .ToList();

        return section with { Title = title, Paragraphs = paragraphs };
    }

    private static TextParagraph Typeset(TextParagraph paragraph, TypographicConvention convention)
    {
        if (paragraph.Kind == TextParagraphKind.Illustration)
        {
            return paragraph;
        }

        return paragraph with { Text = StraightMarks.Typeset(paragraph.Text, convention) };
    }
}
