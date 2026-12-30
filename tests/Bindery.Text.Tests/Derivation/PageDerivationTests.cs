using Bindery.Core.Models;
using Bindery.Core.Ocr;
using Bindery.Core.Text;
using Bindery.Text.Derivation;

namespace Bindery.Text.Tests.Derivation;

public sealed class PageDerivationTests
{
    private readonly StubReadingOrder _readingOrder = new("arranged text");
    private readonly StubClassifier _classifier = new(PageRole.Contents);

    [Fact]
    public void Derive_TakesTheTextFromTheReadingOrder()
    {
        var derived = Derivation().Derive(Layout(0.8));

        Assert.Equal("arranged text", derived.Text);
    }

    [Fact]
    public void Derive_TakesTheRoleFromTheClassifier()
    {
        var derived = Derivation().Derive(Layout(0.8));

        Assert.Equal(PageRole.Contents, derived.SuggestedRole);
    }

    [Fact]
    public void Derive_UsesTheAverageWordConfidence()
    {
        var derived = Derivation().Derive(Layout(0.6, 0.8));

        Assert.Equal(0.7, derived.Confidence!.Value, precision: 6);
    }

    [Fact]
    public void Derive_KeepsTheConfidenceBetweenZeroAndOne()
    {
        Assert.Equal(1, Derivation().Derive(Layout(1.4)).Confidence);
        Assert.Equal(0, Derivation().Derive(Layout(-0.2)).Confidence);
    }

    [Fact]
    public void Derive_HasNoConfidenceForABlankPage()
    {
        var derived = Derivation().Derive(OcrResult.Empty(1000, 1500));

        Assert.Null(derived.Confidence);
    }

    [Fact]
    public void Derive_HandsTheSameLayoutToBothRules()
    {
        var layout = Layout(0.9);

        Derivation().Derive(layout);

        Assert.Same(layout, _readingOrder.Arranged);
        Assert.Same(layout, _classifier.Classified);
    }

    [Fact]
    public void Version_IsTheCurrentVersion()
    {
        Assert.Equal(PageDerivation.CurrentVersion, Derivation().Version);
        Assert.True(PageDerivation.CurrentVersion >= 1);
    }

    private PageDerivation Derivation()
    {
        return new PageDerivation(_readingOrder, _classifier);
    }

    private static OcrResult Layout(params double[] confidences)
    {
        var box = new OcrBoundingBox(0, 0, 10, 10);
        var words = confidences.Select(confidence => new OcrWord("word", box, confidence)).ToList();
        var line = new OcrLine("word", box, null, words);

        return new OcrResult(1000, 1500, [new OcrBlock(box, [line])]);
    }

    private sealed class StubReadingOrder(string text) : IReadingOrder
    {
        public OcrResult? Arranged { get; private set; }

        public string Arrange(OcrResult recognition)
        {
            Arranged = recognition;
            return text;
        }
    }

    private sealed class StubClassifier(PageRole role) : IPageRoleClassifier
    {
        public OcrResult? Classified { get; private set; }

        public PageRole Suggest(OcrResult recognition)
        {
            Classified = recognition;
            return role;
        }
    }
}
