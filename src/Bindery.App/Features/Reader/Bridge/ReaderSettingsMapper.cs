using Bindery.Core.Reading;

namespace Bindery.App.Features.Reader.Bridge;

/// <summary>Turns the reading settings into the names the reader page knows (see <c>settings.js</c>).</summary>
internal static class ReaderSettingsMapper
{
    public static ReaderSettingsJson ToJson(ReaderSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        return new ReaderSettingsJson(
            settings.FontSize,
            NameOf(settings.Font),
            NameOf(settings.LineSpacing),
            NameOf(settings.Margins),
            NameOf(settings.Theme));
    }

    private static string NameOf(ReaderFont font)
    {
        return font switch
        {
            ReaderFont.Sans => "sans",
            _ => "serif",
        };
    }

    private static string NameOf(ReaderLineSpacing spacing)
    {
        return spacing switch
        {
            ReaderLineSpacing.Compact => "compact",
            ReaderLineSpacing.Relaxed => "relaxed",
            _ => "normal",
        };
    }

    private static string NameOf(ReaderMargins margins)
    {
        return margins switch
        {
            ReaderMargins.Narrow => "narrow",
            ReaderMargins.Wide => "wide",
            _ => "normal",
        };
    }

    private static string NameOf(ReaderTheme theme)
    {
        return theme switch
        {
            ReaderTheme.Sepia => "sepia",
            ReaderTheme.Night => "night",
            _ => "day",
        };
    }
}
