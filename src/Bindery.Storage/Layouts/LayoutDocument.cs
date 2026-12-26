using System.Text.Json.Serialization;

namespace Bindery.Storage.Layouts;

/// <summary>
/// The stored form of a page's layout. Property names are short because a page holds hundreds of words;
/// rectangles are <c>[left, top, width, height]</c> in pixels of the recognized image.
/// </summary>
/// <param name="Version">Format version, raised when the shape changes.</param>
/// <param name="Blocks">The blocks in the engine's order.</param>
internal sealed record LayoutDocument(
    [property: JsonPropertyName("v")] int Version,
    [property: JsonPropertyName("b")] IReadOnlyList<LayoutBlock> Blocks);
