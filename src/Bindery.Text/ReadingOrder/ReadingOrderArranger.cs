using Bindery.Core.Ocr;
using Bindery.Core.Text;

namespace Bindery.Text.ReadingOrder;

/// <inheritdoc cref="IReadingOrder"/>
/// <remarks>
/// Uses only the positions of the recognized lines (<see cref="ArrangedPage"/>): regions are separated by a
/// blank line, their rows by a line break.
/// </remarks>
internal sealed class ReadingOrderArranger : IReadingOrder
{
    public string Arrange(OcrResult recognition)
    {
        var page = ArrangedPage.From(recognition);

        return string.Join("\n\n", page.Regions.Select(RegionText));
    }

    private static string RegionText(IReadOnlyList<ArrangedRow> rows)
    {
        return string.Join('\n', rows.Select(row => row.Text));
    }
}
