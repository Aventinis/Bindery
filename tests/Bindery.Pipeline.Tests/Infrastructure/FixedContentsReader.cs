using Bindery.Core.Ocr;
using Bindery.Core.Text;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>Reads one entry from every layout, titled by the layout's width, and counts the layouts read.</summary>
internal sealed class FixedContentsReader : IContentsReader
{
    public int LayoutsRead { get; private set; }

    public IReadOnlyList<ContentsEntry> Read(OcrResult recognition)
    {
        LayoutsRead++;

        return [new ContentsEntry("width " + recognition.ImageWidth, LayoutsRead)];
    }
}
