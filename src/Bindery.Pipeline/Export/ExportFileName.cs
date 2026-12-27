using System.Text;

namespace Bindery.Pipeline.Export;

/// <summary>
/// The file name an e-book is shown and shared under, from the book's title: characters file systems do not
/// allow are left out, runs of spaces become one, and a long title is shortened.
/// </summary>
internal static class ExportFileName
{
    /// <summary>The longest name before the extension.</summary>
    public const int MaxLength = 80;

    /// <summary>The name of a book whose title leaves nothing usable.</summary>
    public const string Fallback = "book";

    private const string Extension = ".epub";

    private const string NotAllowed = "\\/:*?\"<>|";

    public static string From(string title)
    {
        ArgumentNullException.ThrowIfNull(title);

        var name = new StringBuilder(title.Length);

        foreach (var character in title)
        {
            if (char.IsWhiteSpace(character))
            {
                if (name.Length > 0 && name[^1] != ' ')
                {
                    name.Append(' ');
                }

                continue;
            }

            if (char.IsControl(character) || NotAllowed.Contains(character, StringComparison.Ordinal))
            {
                continue;
            }

            name.Append(character);
        }

        var cleaned = name.ToString().Trim().TrimEnd('.');

        if (cleaned.Length > MaxLength)
        {
            cleaned = cleaned[..MaxLength].TrimEnd();
        }

        return (cleaned.Length > 0 ? cleaned : Fallback) + Extension;
    }
}
