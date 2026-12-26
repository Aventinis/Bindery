using Bindery.Core.Ocr;
using Bindery.Core.Text;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>Marks the recognized text as arranged and records the layouts it was given.</summary>
internal sealed class FakeReadingOrder : IReadingOrder
{
    public List<OcrResult> Calls { get; } = [];

    public string Arrange(OcrResult recognition)
    {
        Calls.Add(recognition);

        return "Arranged: " + recognition.Text;
    }
}
