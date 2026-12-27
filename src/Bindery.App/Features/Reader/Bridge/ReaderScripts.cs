using System.Globalization;
using System.Text.Json;
using Bindery.Core.Reading;

namespace Bindery.App.Features.Reader.Bridge;

/// <summary>The calls the app makes on the reader page (<c>window.reader</c> in <c>main.js</c>).</summary>
internal static class ReaderScripts
{
    /// <summary>Jumps to the start of a paragraph of the whole book.</summary>
    public static string GoTo(int paragraph)
    {
        return $"window.reader.goTo({paragraph.ToString(CultureInfo.InvariantCulture)})";
    }

    /// <summary>Loads the book again after the e-book was created anew.</summary>
    public static string Reload()
    {
        return "window.reader.reload()";
    }

    /// <summary>Shows the text with other reading settings.</summary>
    public static string ApplySettings(ReaderSettings settings)
    {
        var json = JsonSerializer.Serialize(ReaderSettingsMapper.ToJson(settings), ReaderJsonContext.Default.ReaderSettingsJson);

        return $"window.reader.applySettings({json})";
    }
}
