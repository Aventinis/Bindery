namespace Bindery.Text.PostProcessing;

/// <summary>The marks of the text the user edits (<see cref="EditableTextFormatter"/>).</summary>
internal static class EditableTextFormat
{
    /// <summary>A line starting with this is a heading.</summary>
    public const string HeadingMarker = "# ";

    /// <summary>Separates paragraphs.</summary>
    public const string ParagraphSeparator = "\n\n";
}
