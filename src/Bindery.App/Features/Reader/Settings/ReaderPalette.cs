using Bindery.Core.Reading;

namespace Bindery.App.Features.Reader.Settings;

/// <summary>
/// The colours of a reader theme for the app's own parts of the reader screen (background while the book opens,
/// the settings panel); the same colours as the reader page's stylesheet.
/// </summary>
/// <param name="Paper">Background of the page.</param>
/// <param name="Ink">Text.</param>
/// <param name="Muted">Secondary text such as row titles.</param>
/// <param name="Panel">Background of the settings panel, set off from the page.</param>
public sealed record ReaderPalette(Color Paper, Color Ink, Color Muted, Color Panel)
{
    private static readonly ReaderPalette DayPalette = new(
        Color.FromArgb("#FBFAF6"),
        Color.FromArgb("#1F1D1A"),
        Color.FromArgb("#8A857C"),
        Color.FromArgb("#FFFFFF"));

    private static readonly ReaderPalette SepiaPalette = new(
        Color.FromArgb("#F4ECD8"),
        Color.FromArgb("#4A3B2A"),
        Color.FromArgb("#9A8A70"),
        Color.FromArgb("#FBF5E8"));

    private static readonly ReaderPalette NightPalette = new(
        Color.FromArgb("#161513"),
        Color.FromArgb("#CFCAC0"),
        Color.FromArgb("#77726A"),
        Color.FromArgb("#24221F"));

    public static ReaderPalette Of(ReaderTheme theme)
    {
        return theme switch
        {
            ReaderTheme.Sepia => SepiaPalette,
            ReaderTheme.Night => NightPalette,
            _ => DayPalette,
        };
    }
}
