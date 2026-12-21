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

    /// <summary>
    /// Resizes the first frame of an encoded image to the exact requested dimensions and encodes it as PNG.
    /// Nearest-neighbor sampling preserves pixel art; linear sampling is the default.
    /// </summary>
    public static byte[]? TryResizeToPng(ReadOnlyMemory<byte> source, int width, int height,
        bool nearestNeighbor = false, long maximumPixels = DefaultMaximumPixels)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumPixels);
        if (source.IsEmpty || (long)width * height > maximumPixels)
        {
            return null;
        }

        using var data = SKData.CreateCopy(source.Span);
        using var codec = SKCodec.Create(data);
        if (codec is null || codec.Info.Width <= 0 || codec.Info.Height <= 0 ||
            (long)codec.Info.Width * codec.Info.Height > maximumPixels)
        {
            return null;
        }

        using var bitmap = SKBitmap.Decode(codec);
        using var resized = bitmap?.Resize(new SKImageInfo(width, height),
            new SKSamplingOptions(nearestNeighbor ? SKFilterMode.Nearest : SKFilterMode.Linear));
        using var encoded = resized?.Encode(SKEncodedImageFormat.Png, 100);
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
