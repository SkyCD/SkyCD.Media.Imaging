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

        using var bitmap = IsTiff(source.Span)
            ? TiffDecoder.TryDecode(source, maximumPixels)
            : TryDecodeWithSkia(source.Span, maximumPixels);
        using var png = bitmap?.Encode(SKEncodedImageFormat.Png, 100);
        return png?.ToArray();
    }

    private static SKBitmap? TryDecodeWithSkia(ReadOnlySpan<byte> source, long maximumPixels)
    {
        using var data = SKData.CreateCopy(source);
        using var codec = SKCodec.Create(data);
        if (codec is null)
        {
            return null;
        }

        var info = codec.Info;
        if (info.Width <= 0 || info.Height <= 0 || (long)info.Width * info.Height > maximumPixels)
        {
            return null;
        }

        return SKBitmap.Decode(codec);
    }

    private static bool IsTiff(ReadOnlySpan<byte> data) =>
        data.StartsWith("II*\0"u8) || data.StartsWith("MM\0*"u8);
}
