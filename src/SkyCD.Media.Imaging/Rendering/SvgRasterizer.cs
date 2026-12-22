using System;
using System.IO;
using SkiaSharp;
using Svg.Skia;

namespace SkyCD.Media.Imaging.Rendering;

/// <summary>Rasterizes SVG artwork to transparent PNG images without requiring a UI toolkit.</summary>
public static class SvgRasterizer
{
    /// <summary>Renders SVG into the requested dimensions, preserving aspect ratio and centering the artwork.</summary>
    /// <remarks>The caller owns the stream. Returns null when the SVG has no drawable bounds or exceeds the pixel budget.</remarks>
    public static byte[]? RenderPng(Stream source, int width, int height, long maximumPixels = 16_777_216)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumPixels);
        if ((long)width * height > maximumPixels)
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

        using var encoded = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        return encoded?.ToArray();
    }
}
