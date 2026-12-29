using System.Globalization;
using Bindery.App.Resources.Strings;

namespace Bindery.App.Features.BookDetails;

/// <summary>
/// A language the book can be set to: its BCP 47 tag and its name in that language, or no language.
/// </summary>
public sealed record LanguageOption(string? Tag, string Name)
{
    /// <summary>Languages in Latin script, which the bundled text recognition reads.</summary>
    private static readonly string[] _tags = ["de", "en", "fr", "es", "it", "nl", "pt", "pl", "cs", "sv", "da", "nb", "fi"];

    /// <summary>"Not set" followed by the offered languages and, if it is none of them, <paramref name="current"/>.</summary>
    public static IReadOnlyList<LanguageOption> All(string? current)
    {
        var options = new List<LanguageOption> { new(null, AppResources.BookDetailsLanguageNone) };
        options.AddRange(_tags.Select(For));

        if (!string.IsNullOrWhiteSpace(current) && options.All(option => option.Tag != current))
        {
            options.Add(For(current));
        }

        return options;
    }

    public override string ToString()
    {
        return Name;
    }

    private static LanguageOption For(string tag)
    {
        try
        {
            var name = CultureInfo.GetCultureInfo(tag).NativeName;

            return new LanguageOption(tag, CultureInfo.CurrentCulture.TextInfo.ToTitleCase(name));
        }
        catch (CultureNotFoundException)
        {
            return new LanguageOption(tag, tag);
        }
    }
}
