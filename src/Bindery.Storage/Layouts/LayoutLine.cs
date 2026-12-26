using System.Text.Json.Serialization;

namespace Bindery.Storage.Layouts;

/// <summary>A stored line: text, rectangle, confidence and words.</summary>
internal sealed record LayoutLine(
    [property: JsonPropertyName("t")] string Text,
    [property: JsonPropertyName("r")] int[] Rect,
    [property: JsonPropertyName("c")] double? Confidence,
    [property: JsonPropertyName("w")] IReadOnlyList<LayoutWord> Words);
