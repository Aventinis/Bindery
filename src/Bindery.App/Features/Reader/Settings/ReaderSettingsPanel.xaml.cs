namespace Bindery.App.Features.Reader.Settings;

/// <summary>
/// The reader's settings panel at the bottom of the screen: font size, typeface, line spacing, margins and colours.
/// Its binding context is the <see cref="ReaderSettingsViewModel"/>.
/// </summary>
public partial class ReaderSettingsPanel : ContentView
{
    public ReaderSettingsPanel()
    {
        InitializeComponent();
    }
}
