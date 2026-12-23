using System;
using System.IO;
using SkiaSharp;
using Svg.Skia;
using SkyCD.Media.Imaging.Conversion;
using ImageConvert = SkyCD.Media.Imaging.Conversion.Convert;

namespace SkyCD.Media.Imaging.Rendering;

/// <summary>Rasterizes SVG artwork to PNG, JPEG or WebP images without requiring a UI toolkit.</summary>
public static class SvgRasterizer
{
    /// <summary>Renders SVG into the requested dimensions and output format, preserving aspect ratio and centering the artwork.</summary>
    /// <remarks>
    /// The caller owns the stream. Returns null for unsupported output formats, SVG with no drawable bounds,
    /// or dimensions exceeding the pixel budget. Transparent padding is preserved by PNG and WebP.
    /// </remarks>
    public static byte[]? Render(Stream source, int width, int height, ImageFormat formatOut, long maximumPixels = 16_777_216)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumPixels);
        var encoder = ImageConvert.GetOutputFormat(formatOut);
        if (encoder is null || (long)width * height > maximumPixels)
        {
            return null;
        }

        using var svg = new SKSvg();
        var picture = svg.Load(source);
        if (picture is null || picture.CullRect.IsEmpty)
        {
            return null;
        }

        var bounds = picture.CullRect;
        var scale = Math.Min(width / bounds.Width, height / bounds.Height);
        using var bitmap = new SKBitmap(new SKImageInfo(width, height));
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        canvas.Translate((width - bounds.Width * scale) / 2, (height - bounds.Height * scale) / 2);
        canvas.Scale(scale);
        canvas.Translate(-bounds.Left, -bounds.Top);
        canvas.DrawPicture(picture);
        canvas.Flush();

        using var encoded = bitmap.Encode(encoder.Value, 100);
        return encoded?.ToArray();
    }
}
