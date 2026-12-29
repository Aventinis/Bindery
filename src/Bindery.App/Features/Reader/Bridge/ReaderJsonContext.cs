using System.Text.Json.Serialization;

namespace Bindery.App.Features.Reader.Bridge;

/// <summary>Source-generated JSON for the messages between the app and the reader page.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(ReaderOutlineJson))]
[JsonSerializable(typeof(ReaderMessage))]
[JsonSerializable(typeof(ReaderSettingsJson))]
internal sealed partial class ReaderJsonContext : JsonSerializerContext;
