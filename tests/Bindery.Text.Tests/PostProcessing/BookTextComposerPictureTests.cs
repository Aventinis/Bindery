using Bindery.Core.Text;
using Bindery.Text.PostProcessing;

namespace Bindery.Text.Tests.PostProcessing;

public sealed class BookTextComposerPictureTests
{
    private readonly BookTextComposer _composer = new([new PageNumberRule(), new RunningLineRule(PageEdge.Top), new RunningLineRule(PageEdge.Bottom)]);
    private readonly Guid _picture = Guid.CreateVersion7();

    [Fact]
    public void Compose_PlacesAPictureBetweenTheParagraphsAroundIt()
    {
        var page = WithPicture(
            Lines.Page(
                Lines.Indented("The boat drifted slowly towards the"),
                Lines.Short("shore."),
                Lines.Indented("Nobody on the beach saw it come"),
                Lines.Short("in.")),
            lineIndex: 2);

        var text = _composer.Compose([page]);

        Assert.Equal(2, text.Paragraphs.Count);
        Assert.Equal(new BookPicture(_picture, page.PageId, 1), Assert.Single(text.Pictures));
    }

    [Fact]
    public void Compose_PlacesAPictureAfterAParagraphThatRunsOnPastIt()
    {
        var page = WithPicture(
            Lines.Page(
                Lines.Indented("The boat drifted slowly towards the"),
                Lines.Full("shore, where nobody on the beach"),
                Lines.Short("saw it."),
                Lines.Indented("Anna waited.")),
            lineIndex: 1);

        var text = _composer.Compose([page]);

        Assert.Equal(1, Assert.Single(text.Pictures).Position);
    }

    [Fact]
    public void Compose_PlacesAPictureAboveThePagesFirstParagraphBeforeIt()
    {
        var first = Lines.Page(Lines.Indented("The boat drifted slowly towards the"), Lines.Short("shore."));
        var second = WithPicture(Lines.Page(Lines.Indented("Nobody on the beach saw it come"), Lines.Short("in.")), lineIndex: 0);

        var text = _composer.Compose([first, second]);

        Assert.Equal(new BookPicture(_picture, second.PageId, 1), Assert.Single(text.Pictures));
    }

    [Fact]
    public void Compose_PlacesAPictureAfterAParagraphCarriedOverFromThePreviousPage()
    {
        var first = Lines.Page(Lines.Indented("The boat drifted slowly towards the"), Lines.Full("shore, where nobody on the beach"));
        var second = WithPicture(
            Lines.Page(Lines.Full("saw it come in until the keel"), Lines.Short("scraped the sand."), Lines.Indented("Anna waited.")),
            lineIndex: 0);

        var text = _composer.Compose([first, second]);

        Assert.Equal(2, text.Paragraphs.Count);
        Assert.Equal(1, Assert.Single(text.Pictures).Position);
    }

    [Fact]
    public void Compose_PlacesAPictureOnAPageWithoutTextAfterWhatCameBefore()
    {
        var first = Lines.Page(Lines.Indented("The boat drifted slowly towards the"), Lines.Short("shore."));
        var picturePage = WithPicture(Lines.Page(), lineIndex: 0);
        var third = Lines.Page(Lines.Indented("Nobody on the beach saw it come"), Lines.Short("in."));

        var text = _composer.Compose([first, picturePage, third]);

        Assert.Equal(new BookPicture(_picture, picturePage.PageId, 1), Assert.Single(text.Pictures));
    }

    [Fact]
    public void Compose_CountsOnlyTheLinesLeftInTheText()
    {
        var page = WithPicture(
            Lines.Page(
                Lines.Indented("The boat drifted slowly towards the"),
                Lines.Short("shore."),
                Lines.Plain("   "),
                Lines.Indented("Nobody on the beach saw it come"),
                Lines.Short("in.")),
            lineIndex: 3);

        Assert.Equal(1, Assert.Single(_composer.Compose([page]).Pictures).Position);
    }

    [Fact]
    public void Compose_ReportsTheLabelsThePagesLeftOut()
    {
        var page = Lines.Page(Lines.Indented("The boat drifted."));
        var label = new RemovedLine(page.PageId, "River", RemovedLineReason.Picture);

        var text = _composer.Compose([page with { RemovedLines = [label] }]);

        Assert.Equal(label, Assert.Single(text.RemovedLines));
    }

    private PageLines WithPicture(PageLines page, int lineIndex)
    {
        return page with { Pictures = [new PageLinePicture(_picture, lineIndex)] };
    }
}
