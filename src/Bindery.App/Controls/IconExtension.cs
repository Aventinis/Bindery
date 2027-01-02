using Bindery.App.Resources.Styles;

namespace Bindery.App.Controls;

/// <summary>
/// An icon of the bundled icon font for toolbar items: <c>IconImageSource="{controls:Icon Glyph={x:Static
/// styles:IconGlyphs.Add}}"</c>. The icon takes the colour of secondary text in the light or dark theme. The toolbar
/// item's text stays: Android shows it on a long press and reads it out with TalkBack.
/// </summary>
[AcceptEmptyServiceProvider]
public sealed class IconExtension : IMarkupExtension<ImageSource>
{
    /// <summary>The glyph, one of <see cref="IconGlyphs"/>.</summary>
    public string Glyph { get; set; } = string.Empty;

    public ImageSource ProvideValue(IServiceProvider serviceProvider)
    {
        var source = new FontImageSource
        {
            FontFamily = IconGlyphs.FontFamily,
            Glyph = Glyph,
            Size = 24,
        };

        AppColors.SetThemed(source, FontImageSource.ColorProperty, "OnSurfaceVariant");

        return source;
    }

    object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider)
    {
        return ProvideValue(serviceProvider);
    }
}
