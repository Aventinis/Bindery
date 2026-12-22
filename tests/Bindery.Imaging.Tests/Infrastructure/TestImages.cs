using System.Buffers.Binary;
using SkiaSharp;

namespace Bindery.Imaging.Tests.Infrastructure;

/// <summary>
/// Creates JPEG files for tests, optionally with an EXIF orientation tag. The simple test image has a red
/// left half and a blue right half.
/// </summary>
internal static class TestImages
{
    private const int JpegQuality = 95;

    public static string WriteJpeg(string directory, int width, int height, ushort? exifOrientation = null)
    {
        using var bitmap = CreateSplitImage(width, height);

        return WriteJpeg(directory, bitmap, exifOrientation);
    }

    /// <summary>Writes <paramref name="bitmap"/> as stored pixels, optionally with an EXIF orientation tag.</summary>
    public static string WriteJpeg(string directory, SKBitmap bitmap, ushort? exifOrientation = null)
    {
        var path = Path.Combine(directory, $"{Guid.NewGuid():N}.jpg");
        byte[] jpeg;

        using (var data = bitmap.Encode(SKEncodedImageFormat.Jpeg, JpegQuality))
        {
            jpeg = data.ToArray();
        }

        if (exifOrientation is { } orientation)
        {
            jpeg = InsertExifOrientation(jpeg, orientation);
        }

        File.WriteAllBytes(path, jpeg);

        return path;
    }

    public static SKBitmap Decode(byte[] jpeg)
    {
        return SKBitmap.Decode(jpeg) ?? throw new InvalidDataException("The thumbnail is not a readable image.");
    }

    public static bool IsRed(SKColor color)
    {
        return color.Red > 180 && color.Blue < 80;
    }

    public static bool IsBlue(SKColor color)
    {
        return color.Blue > 180 && color.Red < 80;
    }

    private static SKBitmap CreateSplitImage(int width, int height)
    {
        var bitmap = new SKBitmap(width, height);
        using var canvas = new SKCanvas(bitmap);
        using var red = new SKPaint { Color = SKColors.Red };
        using var blue = new SKPaint { Color = SKColors.Blue };

        canvas.DrawRect(0, 0, width / 2f, height, red);
        canvas.DrawRect(width / 2f, 0, width / 2f, height, blue);

        return bitmap;
    }

    /// <summary>Inserts an APP1 segment with a minimal EXIF block right after the JPEG start marker.</summary>
    private static byte[] InsertExifOrientation(byte[] jpeg, ushort orientation)
    {
        var tiff = new byte[26];
        "MM"u8.CopyTo(tiff);
        BinaryPrimitives.WriteUInt16BigEndian(tiff.AsSpan(2), 42);
        BinaryPrimitives.WriteUInt32BigEndian(tiff.AsSpan(4), 8);
        BinaryPrimitives.WriteUInt16BigEndian(tiff.AsSpan(8), 1);
        BinaryPrimitives.WriteUInt16BigEndian(tiff.AsSpan(10), 0x0112);
        BinaryPrimitives.WriteUInt16BigEndian(tiff.AsSpan(12), 3);
        BinaryPrimitives.WriteUInt32BigEndian(tiff.AsSpan(14), 1);
        BinaryPrimitives.WriteUInt16BigEndian(tiff.AsSpan(18), orientation);

        var exifHeader = "Exif\0\0"u8;
        var segmentLength = 2 + exifHeader.Length + tiff.Length;

        using var output = new MemoryStream();
        output.Write(jpeg, 0, 2);
        output.WriteByte(0xFF);
        output.WriteByte(0xE1);
        output.WriteByte((byte)(segmentLength >> 8));
        output.WriteByte((byte)segmentLength);
        output.Write(exifHeader);
        output.Write(tiff);
        output.Write(jpeg, 2, jpeg.Length - 2);

        return output.ToArray();
    }
}
