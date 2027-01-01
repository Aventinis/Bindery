namespace Bindery.Epub.Writing;

/// <summary>
/// The text that stands in for an illustration's picture (<c>alt</c>), in the book's language. The labels recognized on
/// the page are not used: they are often misread and say little about the picture.
/// </summary>
internal static class IllustrationAlt
{
    public const string German = "Abbildung";

    public const string Other = "Illustration";

    /// <summary>The word for the resolved language tag of the e-book, e.g. <c>de-AT</c>.</summary>
    public static string For(string language)
    {
        ArgumentNullException.ThrowIfNull(language);

        var primary = language.Split('-')[0];

        return string.Equals(primary, "de", StringComparison.OrdinalIgnoreCase) ? German : Other;
    }
}
