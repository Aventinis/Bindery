using Bindery.Core.Models;
using Bindery.Core.Ocr;
using Bindery.Core.Text;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>
/// Marks the recognized text as arranged, suggests <see cref="Role"/> and records the layouts it was given; throws
/// for layouts whose text is <see cref="FailOnText"/>.
/// </summary>
internal sealed class FakePageDerivation : IPageDerivation
{
    public int Version { get; set; } = 3;

    public PageRole Role { get; set; } = PageRole.Text;

    public string? FailOnText { get; set; }

    public List<OcrResult> Calls { get; } = [];

    public DerivedPage Derive(OcrResult layout)
    {
        Calls.Add(layout);

        if (layout.Text == FailOnText)
        {
            throw new InvalidOperationException("The layout cannot be derived.");
        }

        var confidence = layout.AverageWordConfidence is { } value ? Math.Clamp(value, 0, 1) : (double?)null;

        return new DerivedPage("Arranged: " + layout.Text, confidence, Role);
    }
}
