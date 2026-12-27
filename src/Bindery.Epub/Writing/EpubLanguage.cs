using System.Text.RegularExpressions;

namespace Bindery.Epub.Writing;

/// <summary>
/// The language an e-book declares: the book's BCP 47 tag, or <see cref="Undetermined"/> if it has none or an
/// invalid one – an EPUB must name a language.
/// </summary>
internal static partial class EpubLanguage
{
    /// <summary>The BCP 47 tag for an undetermined language.</summary>
    public const string Undetermined = "und";

    public static string Resolve(string? language)
    {
        var tag = language?.Trim();

        return tag is { Length: > 0 } && Tag().IsMatch(tag) ? tag : Undetermined;
    }

    /// <summary>A primary language subtag of 2–3 letters, optionally followed by subtags such as a region.</summary>
    [GeneratedRegex("^[A-Za-z]{2,3}(-[A-Za-z0-9]{1,8})*$")]
    private static partial Regex Tag();
}
