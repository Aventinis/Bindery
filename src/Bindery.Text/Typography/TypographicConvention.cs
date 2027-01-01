namespace Bindery.Text.Typography;

/// <summary>Which typographic marks replace the straight ones of a book.</summary>
internal enum TypographicConvention
{
    /// <summary>Unknown: only apostrophes between letters and before numbers are set.</summary>
    Neutral,

    /// <summary>British and American: <c>‘…’</c>, <c>“…”</c>, apostrophe <c>’</c>.</summary>
    English,

    /// <summary>
    /// German with guillemets (<c>»…«</c>, <c>›…‹</c>): straight single marks are apostrophes (<c>Zeus’</c>); straight
    /// double marks are left alone.
    /// </summary>
    GermanGuillemets,

    /// <summary>German with low marks: <c>„…“</c>; straight single marks may be <c>‚…‘</c> or apostrophes.</summary>
    GermanLow,
}
