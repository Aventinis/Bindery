using System.Text.RegularExpressions;

namespace Bindery.Architecture.Tests;

/// <summary>
/// Guards the shared visual language (docs/architecture/ui-style.md): the app's screens take colours and font sizes
/// from the tokens and styles in <c>Resources/Styles</c>, never from values of their own.
/// </summary>
public sealed partial class StyleRulesTests
{
    /// <summary>Colour values in code that are not tokens: the reader's palettes are content the user chooses (#16).</summary>
    private static readonly string[] _colourCodeExceptions = [Path.Combine("Reader", "Settings", "ReaderPalette.cs")];

    private static string AppDirectory => Path.Combine(RepositoryLayout.SourceDirectory, RepositoryLayout.AppProjectName);

    private static string FeaturesDirectory => Path.Combine(AppDirectory, "Features");

    public static TheoryData<string> ScreenFiles()
    {
        var files = Directory
            .GetFiles(FeaturesDirectory, "*.xaml", SearchOption.AllDirectories)
            .Append(Path.Combine(AppDirectory, "AppShell.xaml"))
            .Select(path => Path.GetRelativePath(AppDirectory, path))
            .Order(StringComparer.Ordinal);

        return [.. files];
    }

    public static TheoryData<string> FeatureCodeFiles()
    {
        var files = Directory
            .GetFiles(FeaturesDirectory, "*.cs", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(FeaturesDirectory, path))
            .Where(path => !_colourCodeExceptions.Contains(path))
            .Order(StringComparer.Ordinal);

        return [.. files];
    }

    [Theory]
    [MemberData(nameof(ScreenFiles))]
    public void Screen_UsesNoColourValues(string file)
    {
        var text = File.ReadAllText(Path.Combine(AppDirectory, file));

        Assert.Empty(Offences(text, HexColour()));
        Assert.Empty(Offences(text, NamedColourAttribute()));
        Assert.Empty(Offences(text, NamedColourSetter()));
    }

    [Theory]
    [MemberData(nameof(ScreenFiles))]
    public void Screen_UsesNoFontSizeValues(string file)
    {
        var text = File.ReadAllText(Path.Combine(AppDirectory, file));

        Assert.Empty(Offences(text, FontSizeAttribute()));
        Assert.Empty(Offences(text, FontSizeSetter()));
    }

    [Theory]
    [MemberData(nameof(FeatureCodeFiles))]
    public void FeatureCode_UsesNoColourValues(string file)
    {
        var text = File.ReadAllText(Path.Combine(FeaturesDirectory, file));

        Assert.Empty(Offences(text, ColourInCode()));
    }

    [Fact]
    public void Rules_FindColourAndFontSizeValues()
    {
        // The guard must keep working: each of these is what a screen must not contain.
        Assert.Single(Offences("""<Label TextColor="#E67E22" />""", HexColour()));
        Assert.Single(Offences("""<Grid BackgroundColor="Black" />""", NamedColourAttribute()));
        Assert.Single(Offences("""<Setter Property="TextColor" Value="White" />""", NamedColourSetter()));
        Assert.Single(Offences("""<Label FontSize="13" />""", FontSizeAttribute()));
        Assert.Single(Offences("""<Setter Property="FontSize" Value="13" />""", FontSizeSetter()));
        Assert.Single(Offences("""var red = Color.FromArgb("#C0392B");""", ColourInCode()));
        Assert.Single(Offences("""label.TextColor = Colors.White;""", ColourInCode()));
    }

    [Fact]
    public void Rules_AllowTokensAndTransparent()
    {
        Assert.Empty(Offences("""<Label TextColor="{StaticResource OnOverlay}" />""", NamedColourAttribute()));
        Assert.Empty(Offences("""<Button BackgroundColor="Transparent" />""", NamedColourAttribute()));
        Assert.Empty(Offences("""<Label FontSize="{StaticResource FontSizeBody}" />""", FontSizeAttribute()));
        Assert.Empty(Offences("""var color = AppColors.Get("PhotoMarkError");""", ColourInCode()));
    }

    private static List<string> Offences(string text, Regex rule)
    {
        return [.. rule.Matches(text).Select(match => match.Value)];
    }

    [GeneratedRegex("#[0-9A-Fa-f]{3,8}\\b")]
    private static partial Regex HexColour();

    [GeneratedRegex("""\b\w*(Color|Stroke|Fill|Brush)="(?!\{)(?!Transparent")[^"]+(?=")""")]
    private static partial Regex NamedColourAttribute();

    [GeneratedRegex("""Property="\w*(Color|Stroke|Fill|Brush)"\s+Value="(?!\{)(?!Transparent")[^"]+(?=")""")]
    private static partial Regex NamedColourSetter();

    [GeneratedRegex("""\bFontSize="(?!\{)[^"]+(?=")""")]
    private static partial Regex FontSizeAttribute();

    [GeneratedRegex("""Property="FontSize"\s+Value="(?!\{)[^"]+(?=")""")]
    private static partial Regex FontSizeSetter();

    [GeneratedRegex("""\b(Color\.From\w+|Colors\.\w+)""")]
    private static partial Regex ColourInCode();
}
