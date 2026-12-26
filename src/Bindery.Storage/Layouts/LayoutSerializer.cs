using System.Text.Json;
using Bindery.Core.Ocr;

namespace Bindery.Storage.Layouts;

/// <summary>Converts a recognized layout to the compact JSON stored in <c>page_layouts</c> and back.</summary>
internal static class LayoutSerializer
{
    /// <summary>The current format version of <see cref="LayoutDocument"/>.</summary>
    public const int CurrentVersion = 1;

    public static string Serialize(OcrResult layout)
    {
        ArgumentNullException.ThrowIfNull(layout);

        var document = new LayoutDocument(CurrentVersion, [.. layout.Blocks.Select(ToStored)]);

        return JsonSerializer.Serialize(document, LayoutJsonContext.Default.LayoutDocument);
    }

    /// <exception cref="InvalidDataException">The JSON is not a layout of a known version.</exception>
    public static OcrResult Deserialize(string json, int imageWidth, int imageHeight)
    {
        ArgumentNullException.ThrowIfNull(json);

        LayoutDocument? document;

        try
        {
            document = JsonSerializer.Deserialize(json, LayoutJsonContext.Default.LayoutDocument);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException("The stored layout is not valid JSON.", exception);
        }

        if (document is null || document.Version != CurrentVersion)
        {
            throw new InvalidDataException($"The stored layout has an unknown version ({document?.Version}).");
        }

        return new OcrResult(imageWidth, imageHeight, [.. document.Blocks.Select(FromStored)]);
    }

    private static LayoutBlock ToStored(OcrBlock block)
    {
        return new LayoutBlock(ToRect(block.Bounds), [.. block.Lines.Select(ToStored)]);
    }

    private static LayoutLine ToStored(OcrLine line)
    {
        return new LayoutLine(line.Text, ToRect(line.Bounds), line.Confidence, [.. line.Words.Select(ToStored)]);
    }

    private static LayoutWord ToStored(OcrWord word)
    {
        return new LayoutWord(word.Text, ToRect(word.Bounds), word.Confidence);
    }

    private static OcrBlock FromStored(LayoutBlock block)
    {
        return new OcrBlock(FromRect(block.Rect), [.. block.Lines.Select(FromStored)]);
    }

    private static OcrLine FromStored(LayoutLine line)
    {
        return new OcrLine(line.Text, FromRect(line.Rect), line.Confidence, [.. line.Words.Select(FromStored)]);
    }

    private static OcrWord FromStored(LayoutWord word)
    {
        return new OcrWord(word.Text, FromRect(word.Rect), word.Confidence);
    }

    private static int[] ToRect(OcrBoundingBox box)
    {
        return [box.Left, box.Top, box.Width, box.Height];
    }

    private static OcrBoundingBox FromRect(int[] rect)
    {
        if (rect is not { Length: 4 })
        {
            throw new InvalidDataException("A stored rectangle does not have four values.");
        }

        return new OcrBoundingBox(rect[0], rect[1], rect[2], rect[3]);
    }
}
