namespace Bindery.App.Features.Reader.Bridge;

/// <summary>
/// A message from the reader page: <c>ready</c>, <c>position</c> (with paragraph, offset and progress),
/// <c>menu</c> (a tap in the middle) or <c>error</c> (with a message).
/// </summary>
internal sealed record ReaderMessage(string Type, int? Paragraph, int? Offset, double? Progress, string? Message);
