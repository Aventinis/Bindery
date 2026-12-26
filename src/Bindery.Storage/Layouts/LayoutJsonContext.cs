using System.Text.Json.Serialization;

namespace Bindery.Storage.Layouts;

/// <summary>Source-generated JSON metadata for the stored layout; needs no reflection, so it survives trimming.</summary>
[JsonSourceGenerationOptions(DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(LayoutDocument))]
internal sealed partial class LayoutJsonContext : JsonSerializerContext;
