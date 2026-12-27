namespace Bindery.Core.Reading;

/// <summary>
/// How the reader shows the text. The settings apply to every book; the reading position does not depend on them.
/// </summary>
/// <param name="FontSize">Size of the body text in CSS pixels, from <see cref="MinFontSize"/> to
/// <see cref="MaxFontSize"/> in steps of <see cref="FontSizeStep"/>.</param>
/// <param name="Font">Typeface of the text.</param>
/// <param name="LineSpacing">Space between the lines.</param>
/// <param name="Margins">Space around the text.</param>
/// <param name="Theme">Colours of paper and text.</param>
public sealed record ReaderSettings(
    int FontSize,
    ReaderFont Font,
    ReaderLineSpacing LineSpacing,
    ReaderMargins Margins,
    ReaderTheme Theme)
{
    public const int MinFontSize = 14;
    public const int MaxFontSize = 30;
    public const int FontSizeStep = 2;
    public const int DefaultFontSize = 18;

    /// <summary>The settings before the reader changed anything.</summary>
    public static ReaderSettings Default { get; } = new(
        DefaultFontSize,
        ReaderFont.Serif,
        ReaderLineSpacing.Normal,
        ReaderMargins.Normal,
        ReaderTheme.Day);

    /// <summary>Whether the text can be made smaller.</summary>
    public bool CanShrink => FontSize > MinFontSize;

    /// <summary>Whether the text can be made larger.</summary>
    public bool CanGrow => FontSize < MaxFontSize;

    /// <summary>The settings with the text one step smaller, never below <see cref="MinFontSize"/>.</summary>
    public ReaderSettings Smaller()
    {
        return this with { FontSize = ClampFontSize(FontSize - FontSizeStep) };
    }

    /// <summary>The settings with the text one step larger, never above <see cref="MaxFontSize"/>.</summary>
    public ReaderSettings Larger()
    {
        return this with { FontSize = ClampFontSize(FontSize + FontSizeStep) };
    }

    /// <summary>A font size within <see cref="MinFontSize"/> and <see cref="MaxFontSize"/>.</summary>
    public static int ClampFontSize(int fontSize)
    {
        return Math.Clamp(fontSize, MinFontSize, MaxFontSize);
    }
}
