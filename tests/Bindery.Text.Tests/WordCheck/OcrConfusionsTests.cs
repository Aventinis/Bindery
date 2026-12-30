using Bindery.Text.WordCheck;

namespace Bindery.Text.Tests.WordCheck;

public sealed class OcrConfusionsTests
{
    [Theory]
    [InlineData("Madchen", "Mädchen")]
    [InlineData("Mädchen", "Madchen")]
    [InlineData("fur", "für")]
    [InlineData("schon", "schön")]
    [InlineData("Uber", "Über")]
    [InlineData("groBe", "große")]
    [InlineData("grosse", "große")]
    [InlineData("Narne", "Name")]
    [InlineData("lch", "Ich")]
    [InlineData("1ch", "lch")]
    [InlineData("liaben", "haben")]
    [InlineData("Haclen", "Haden")]
    [InlineData("clas", "das")]
    [InlineData("dcr", "der")]
    [InlineData("nnd", "und")]
    [InlineData("Ieise", "leise")]
    [InlineData("iiber", "über")]
    [InlineData("fief", "tief")]
    public void Variants_UndoTypicalMisreadings(string word, string expected)
    {
        Assert.Contains(expected, OcrConfusions.Variants(word));
    }

    [Fact]
    public void Variants_ChangeOnePlaceAtATime()
    {
        var variants = OcrConfusions.Variants("aa").ToList();

        Assert.Contains("äa", variants);
        Assert.Contains("aä", variants);
        Assert.DoesNotContain("ää", variants);
    }

    [Fact]
    public void Variants_HaveNoDuplicatesAndNotTheWordItself()
    {
        var variants = OcrConfusions.Variants("Mutter").ToList();

        Assert.Equal(variants.Distinct().Count(), variants.Count);
        Assert.DoesNotContain("Mutter", variants);
    }

    [Fact]
    public void Variants_OfAWordWithoutConfusableLettersAreEmpty()
    {
        Assert.Empty(OcrConfusions.Variants("xyz"));
    }
}
