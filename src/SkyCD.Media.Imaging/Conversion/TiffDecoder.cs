using System;
using System.Buffers.Binary;
using System.IO;
using BitMiracle.LibTiff.Classic;
using SkiaSharp;

namespace SkyCD.Media.Imaging.Conversion;

internal static class TiffDecoder
{
    internal static SKBitmap? TryDecode(ReadOnlyMemory<byte> source, long maximumPixels)
    {
        using var stream = new MemoryStream(source.ToArray(), writable: false);
        using var tiff = Tiff.ClientOpen("image", "r", stream, new TiffStream());
        var width = tiff?.GetField(TiffTag.IMAGEWIDTH)?[0].ToInt() ?? 0;
        var height = tiff?.GetField(TiffTag.IMAGELENGTH)?[0].ToInt() ?? 0;
        var pixels = (long)width * height;
        if (tiff is null || width <= 0 || height <= 0 || pixels > Math.Min(maximumPixels, Array.MaxLength / 4))
        {
            return null;
        }

        var raster = new int[(int)pixels];
        if (!tiff.ReadRGBAImageOriented(width, height, raster, Orientation.TOPLEFT, stopOnError: true))
        {
            return null;
        }

        // LibTiff returns premultiplied RGBA packed with red in the least significant byte.
        var bitmap = new SKBitmap(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
        var destination = bitmap.GetPixelSpan();
        for (var index = 0; index < raster.Length; index++)
        {
            BinaryPrimitives.WriteInt32LittleEndian(destination[(index * 4)..], raster[index]);
        }

        return bitmap;
    }
}
