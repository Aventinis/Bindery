using Bindery.Core.Text;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>Writes the lines prefixed with <c>formatted:</c>, one per line.</summary>
internal sealed class RecordingEditableTextFormatter : IEditableTextFormatter
{
    public string Format(PageLines page)
    {
        return string.Join('\n', page.Lines.Select(line => "formatted: " + line.Text));
    }
}
