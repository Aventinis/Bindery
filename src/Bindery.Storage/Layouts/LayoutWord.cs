using System.Text.Json.Serialization;

namespace Bindery.Storage.Layouts;

/// <summary>A stored word: text, rectangle and confidence.</summary>
internal sealed record LayoutWord(
    [property: JsonPropertyName("t")] string Text,
    [property: JsonPropertyName("r")] int[] Rect,
    [property: JsonPropertyName("c")] double? Confidence);
