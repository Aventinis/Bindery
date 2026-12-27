namespace Bindery.App.Features.Reader.Bridge;

/// <summary>The reading settings as the reader page takes them: names its stylesheet knows, the size in pixels.</summary>
internal sealed record ReaderSettingsJson(int FontSize, string Font, string LineSpacing, string Margins, string Theme);
