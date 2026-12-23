using System;
using SkiaSharp;

namespace SkyCD.Media.Imaging.Conversion;

/// <summary>Converts and resizes the first frame of an encoded image.</summary>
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
        var encoder = GetOutputFormat(formatOut);
        if (source.IsEmpty || encoder is null)
        {
            return null;
        }

        using var bitmap = formatIn == ImageFormat.Tiff
            ? TryDecodeTiff(source, maximumPixels)
            : TryDecodeWithSkia(source.Span, maximumPixels, formatIn);
        using var encoded = bitmap?.Encode(encoder.Value, 100);
        return encoded?.ToArray();
    }

    /// <summary>
    /// Resizes the first frame of an encoded image to the exact requested dimensions and encodes it as PNG, JPEG, or WebP.
    /// Nearest-neighbor sampling preserves pixel art; linear sampling is the default.
    /// Returns null for unsupported output formats, undecodable inputs, or images outside the pixel limit.
    /// </summary>
    public static byte[]? TryResize(ReadOnlyMemory<byte> source, int width, int height, ImageFormat formatOut,
        bool nearestNeighbor = false, long maximumPixels = DefaultMaximumPixels)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumPixels);
        var encoder = GetOutputFormat(formatOut);
        if (source.IsEmpty || encoder is null || (long)width * height > maximumPixels)
        {
            return null;
        }

        using var bitmap = TryDecodeWithSkia(source.Span, maximumPixels);
        using var resized = bitmap?.Resize(new SKImageInfo(width, height),
            new SKSamplingOptions(nearestNeighbor ? SKFilterMode.Nearest : SKFilterMode.Linear));
        using var encoded = resized?.Encode(encoder.Value, 100);
        return encoded?.ToArray();
    }

    internal static SKEncodedImageFormat? GetOutputFormat(ImageFormat format) => format switch
    {
        ImageFormat.Png => SKEncodedImageFormat.Png,
        ImageFormat.Jpeg => SKEncodedImageFormat.Jpeg,
        ImageFormat.WebP => SKEncodedImageFormat.Webp,
        _ => null
    };

    private static SKBitmap? TryDecodeWithSkia(
        ReadOnlySpan<byte> source, long maximumPixels, ImageFormat? formatIn = null)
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
        if (formatIn is not null && expectedFormat is null)
        {
            return null;
        }

        using var data = SKData.CreateCopy(source);
        using var codec = SKCodec.Create(data);
        if (codec is null || (expectedFormat is { } expected && codec.EncodedFormat != expected))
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
