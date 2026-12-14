using System;
using SkiaSharp;

namespace SkyCD.Media.Imaging;

/// <summary>Converts the first frame of an encoded image to PNG without resizing it.</summary>
public static class PngTranscoder
{
    /// <summary>Returns null for unsupported images or images larger than the pixel limit.</summary>
    public static byte[]? TryConvert(ReadOnlyMemory<byte> source, long maximumPixels)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumPixels);
        if (source.IsEmpty)
        {
            return null;
        }

        using var data = SKData.CreateCopy(source.Span);
        using var codec = SKCodec.Create(data);
        if (codec is null)
        {
            return OperatingSystem.IsMacOS() && IsTiff(source.Span)
                ? MacTiffPngConverter.TryConvert(source, maximumPixels)
                : null;
        }

        var info = codec.Info;
        if (info.Width <= 0 || info.Height <= 0 || (long)info.Width * info.Height > maximumPixels)
        {
            return null;
        }

        using var bitmap = SKBitmap.Decode(codec);
        using var png = bitmap?.Encode(SKEncodedImageFormat.Png, 100);
        return png?.ToArray();
    }

    private static bool IsTiff(ReadOnlySpan<byte> data) =>
        data.StartsWith("II*\0"u8) || data.StartsWith("MM\0*"u8);
}
