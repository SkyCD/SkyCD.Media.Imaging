using System;
using SkiaSharp;

namespace SkyCD.Media.Imaging.Conversion;

/// <summary>Converts the first frame of an encoded image without resizing it.</summary>
public static class Convert
{
    private const long DefaultMaximumPixels = 16_777_216;

    /// <summary>
    /// Converts the supplied input format to PNG, JPEG, or WebP.
    /// Returns null if the data does not match the input format, the output format is unsupported,
    /// or the image exceeds the pixel limit. The default limit is 16,777,216 pixels.
    /// </summary>
    public static byte[]? TryConvert(
        ReadOnlyMemory<byte> source, ImageFormat formatIn, ImageFormat formatOut,
        long maximumPixels = DefaultMaximumPixels)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumPixels);
        var encoder = formatOut switch
        {
            ImageFormat.Png => SKEncodedImageFormat.Png,
            ImageFormat.Jpeg => SKEncodedImageFormat.Jpeg,
            ImageFormat.WebP => SKEncodedImageFormat.Webp,
            _ => (SKEncodedImageFormat?)null
        };
        if (source.IsEmpty || encoder is null)
        {
            return null;
        }

        using var bitmap = formatIn == ImageFormat.Tiff
            ? TryDecodeTiff(source, maximumPixels)
            : TryDecodeWithSkia(source.Span, formatIn, maximumPixels);
        using var encoded = bitmap?.Encode(encoder.Value, 100);
        return encoded?.ToArray();
    }

    private static SKBitmap? TryDecodeWithSkia(
        ReadOnlySpan<byte> source, ImageFormat formatIn, long maximumPixels)
    {
        var expectedFormat = formatIn switch
        {
            ImageFormat.Png => SKEncodedImageFormat.Png,
            ImageFormat.Jpeg => SKEncodedImageFormat.Jpeg,
            ImageFormat.WebP => SKEncodedImageFormat.Webp,
            ImageFormat.Ico => SKEncodedImageFormat.Ico,
            ImageFormat.Bmp => SKEncodedImageFormat.Bmp,
            ImageFormat.Gif => SKEncodedImageFormat.Gif,
            _ => (SKEncodedImageFormat?)null
        };
        if (expectedFormat is null)
        {
            return null;
        }

        using var data = SKData.CreateCopy(source);
        using var codec = SKCodec.Create(data);
        if (codec is null || codec.EncodedFormat != expectedFormat.Value)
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

    private static SKBitmap? TryDecodeTiff(ReadOnlyMemory<byte> source, long maximumPixels) =>
        source.Span.StartsWith("II*\0"u8) || source.Span.StartsWith("MM\0*"u8)
            ? TiffDecoder.TryDecode(source, maximumPixels)
            : null;
}
