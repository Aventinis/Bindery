namespace Bindery.Text.Typography;

/// <summary>Chooses the <see cref="TypographicConvention"/> of a book.</summary>
internal static class TypographicConventions
{
    /// <summary>
    /// The convention of a book whose prevailing opening mark is <paramref name="style"/>. Without a clear style the
    /// book's <paramref name="language"/> decides: English books use English marks, German books are taken to use
    /// guillemets – the safer choice, as it only sets apostrophes.
    /// </summary>
    public static TypographicConvention For(char? style, string? language)
    {
        return style switch
        {
            '\'' or '"' or '‘' or '“' => TypographicConvention.English,
            '»' or '›' => TypographicConvention.GermanGuillemets,
            '„' or '‚' => TypographicConvention.GermanLow,
            _ => ForLanguage(language),
        };
    }

    private static TypographicConvention ForLanguage(string? language)
    {
        var primary = language?.Split('-', '_')[0];

        if (string.Equals(primary, "en", StringComparison.OrdinalIgnoreCase))
        {
            return TypographicConvention.English;
        }

        return string.Equals(primary, "de", StringComparison.OrdinalIgnoreCase)
            ? TypographicConvention.GermanGuillemets
            : TypographicConvention.Neutral;
    }
}
