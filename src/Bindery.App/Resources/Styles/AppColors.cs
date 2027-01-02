namespace Bindery.App.Resources.Styles;

/// <summary>
/// The colour tokens of <c>Resources/Styles/Colors.xaml</c> for code that draws or builds views itself: code uses
/// the same tokens as the XAML, never colour values of its own.
/// </summary>
public static class AppColors
{
    /// <summary>The colour of the token <paramref name="key"/>.</summary>
    public static Color Get(string key)
    {
        if (Application.Current?.Resources.TryGetValue(key, out var value) == true && value is Color color)
        {
            return color;
        }

        throw new KeyNotFoundException($"The colour token '{key}' is missing from Colors.xaml.");
    }

    /// <summary>Makes <paramref name="property"/> follow the light or dark variant of the token (<c>{key}Light</c>, <c>{key}Dark</c>).</summary>
    public static void SetThemed(BindableObject target, BindableProperty property, string key)
    {
        ArgumentNullException.ThrowIfNull(target);

        target.SetAppThemeColor(property, Get(key + "Light"), Get(key + "Dark"));
    }
}
