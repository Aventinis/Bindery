using Bindery.Core.Models;
using Bindery.Core.Text;
using Bindery.Text.Typography;

namespace Bindery.Text.Tests.Typography;

public sealed class TypesetterTests
{
    private static readonly Guid _page = Guid.CreateVersion7();

    private readonly Typesetter _typesetter = new();

    [Fact]
    public void Typeset_FollowsTheBookStyleOverItsLanguage()
    {
        var sections = Sections(Enumerable.Repeat("'Come in,' said Anna. 'Don't!'", 3));

        var typeset = _typesetter.Typeset(sections, "de");

        Assert.All(typeset[0].Paragraphs, paragraph => Assert.Equal("‘Come in,’ said Anna. ‘Don’t!’", paragraph.Text));
    }

    [Fact]
    public void Typeset_UsesTheLanguageWithoutAClearStyle()
    {
        var sections = Sections(["Don't go, 'Anna."]);

        Assert.Equal("Don’t go, ‘Anna.", Text(_typesetter.Typeset(sections, "en")));
        Assert.Equal("Don’t go, 'Anna.", Text(_typesetter.Typeset(sections, "de")));
    }

    [Fact]
    public void Typeset_SetsTitlesAndHeadings()
    {
        var heading = new TextParagraph(_page, "The \"Silver\" Lake", TextParagraphKind.Heading);
        var section = new ChapterText(Guid.CreateVersion7(), "The \"Silver\" Lake", [heading]);

        var typeset = Assert.Single(_typesetter.Typeset([section], "en"));

        Assert.Equal("The “Silver” Lake", typeset.Title);
        Assert.Equal("The “Silver” Lake", Assert.Single(typeset.Paragraphs).Text);
        Assert.Equal(section.ChapterId, typeset.ChapterId);
    }

    [Fact]
    public void Typeset_SetsDashesAndEllipsesAfterTheMarks()
    {
        var sections = Sections(["'Wait - Ben, I -' Anna stopped. 'Well...'"]);

        Assert.Equal("‘Wait – Ben, I –’ Anna stopped. ‘Well…’", Text(_typesetter.Typeset(sections, "en")));
    }

    [Fact]
    public void Typeset_SetsDashesInTitles()
    {
        var heading = new TextParagraph(_page, "Part One - The Harbour", TextParagraphKind.Heading);
        var section = new ChapterText(Guid.CreateVersion7(), "Part One - The Harbour", [heading]);

        var typeset = Assert.Single(_typesetter.Typeset([section], "de"));

        Assert.Equal("Part One – The Harbour", typeset.Title);
        Assert.Equal("Part One – The Harbour", Assert.Single(typeset.Paragraphs).Text);
    }

    [Fact]
    public void Typeset_LeavesPicturesAndUntitledSections()
    {
        var picture = new TextParagraph(_page, "'", TextParagraphKind.Illustration);
        var section = new ChapterText(null, null, [picture], ChapterLevel.Part);

        var typeset = Assert.Single(_typesetter.Typeset([section], "en"));

        Assert.Null(typeset.Title);
        Assert.Equal(ChapterLevel.Part, typeset.Level);
        Assert.Same(picture, Assert.Single(typeset.Paragraphs));
    }

    [Fact]
    public void Typeset_NoSections()
    {
        Assert.Empty(_typesetter.Typeset([], "en"));
    }

    private static List<ChapterText> Sections(IEnumerable<string> texts)
    {
        var paragraphs = texts
            .Select(text => new TextParagraph(_page, text, TextParagraphKind.Paragraph))
            .ToList();

        return [new ChapterText(null, null, paragraphs)];
    }

    private static string Text(IReadOnlyList<ChapterText> sections)
    {
        return Assert.Single(Assert.Single(sections).Paragraphs).Text;
    }
}
