using System.Text.Json.Serialization;

namespace Bindery.Storage.Layouts;

/// <summary>A stored block: its rectangle and lines.</summary>
internal sealed record LayoutBlock(
    [property: JsonPropertyName("r")] int[] Rect,
    [property: JsonPropertyName("l")] IReadOnlyList<LayoutLine> Lines);
