using Bindery.Core.Text;

namespace Bindery.Text.Tests.PostProcessing;

/// <summary>
/// Builds synthetic lines with metrics, in line heights: a column 30 line heights wide, body lines 1 high and
/// 0.4 apart. Texts are made up.
/// </summary>
internal static class Lines
{
    /// <summary>A full line of running text.</summary>
    public static TextLine Full(string text, int block = 0)
    {
        return At(text, block, indent: 0, rightGap: 0);
    }

    /// <summary>A full line that starts a paragraph with an indent.</summary>
    public static TextLine Indented(string text, int block = 0)
    {
        return At(text, block, indent: 1.5, rightGap: 0);
    }

    /// <summary>The short last line of a paragraph.</summary>
    public static TextLine Short(string text, int block = 0, double indent = 0)
    {
        return At(text, block, indent, rightGap: 12);
    }

    /// <summary>A short centred line, such as a running header or a title.</summary>
    public static TextLine Centred(string text, int block = 0, double height = 1, double gapBefore = 0.4)
    {
        return new TextLine(text, block, new TextLineMetrics(10, 10, gapBefore, height, 0));
    }

    /// <summary>A line at the given place.</summary>
    public static TextLine At(string text, int block, double indent, double rightGap, double height = 1, double gapBefore = 0.4)
    {
        var centreOffset = (indent - rightGap) / 2;

        return new TextLine(text, block, new TextLineMetrics(indent, rightGap, gapBefore, height, centreOffset));
    }

    /// <summary>A line without metrics, as in a text the user wrote.</summary>
    public static TextLine Plain(string text, int block = 0)
    {
        return new TextLine(text, block, null);
    }

    public static PageLines Page(params TextLine[] lines)
    {
        return new PageLines(Guid.CreateVersion7(), lines);
    }
}
