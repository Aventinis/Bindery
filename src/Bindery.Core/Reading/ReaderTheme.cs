namespace Bindery.Core.Reading;

/// <summary>The colours of paper and text in the reader. Values are persisted – never renumber them.</summary>
public enum ReaderTheme
{
    /// <summary>Dark text on light paper.</summary>
    Day = 0,

    /// <summary>Brown text on warm paper.</summary>
    Sepia = 1,

    /// <summary>Light text on a dark background.</summary>
    Night = 2,
}
