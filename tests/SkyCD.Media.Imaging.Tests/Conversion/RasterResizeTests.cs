using System.IO;
using SkiaSharp;
using SkyCD.Media.Imaging.Rendering;
using SkyCD.Media.Imaging.Conversion;
using Xunit;
using ImageConvert = SkyCD.Media.Imaging.Conversion.Convert;

namespace SkyCD.Media.Imaging.Tests.Conversion;

public sealed class RasterResizeTests
{
    [Fact]
    public void ResizesRasterAndRejectsOversizedOutput()
    {
        using var original = new SKBitmap(2, 2);
        original.Erase(SKColors.Red);
        using var png = original.Encode(SKEncodedImageFormat.Png, 100);
        var output = ImageConvert.TryResize(png.ToArray(), 8, 4, ImageFormat.Png, nearestNeighbor: true);
        Assert.NotNull(output);
        using var bitmap = SKBitmap.Decode(output);
        Assert.Equal(8, bitmap.Width);
        Assert.Equal(4, bitmap.Height);
        Assert.Equal(SKColors.Red, bitmap.GetPixel(7, 3));
        Assert.Null(ImageConvert.TryResize(png.ToArray(), 8, 4, ImageFormat.Png, maximumPixels: 31));
    }

    [Theory]
    [InlineData(ImageFormat.Png, SKEncodedImageFormat.Png)]
    [InlineData(ImageFormat.Jpeg, SKEncodedImageFormat.Jpeg)]
    [InlineData(ImageFormat.WebP, SKEncodedImageFormat.Webp)]
    public void ResizesToRequestedFormat(ImageFormat output, SKEncodedImageFormat expected)
    {
        using var original = new SKBitmap(2, 2);
        original.Erase(SKColors.Red);
        using var png = original.Encode(SKEncodedImageFormat.Png, 100);

        var resized = ImageConvert.TryResize(png.ToArray(), 8, 4, output);

        Assert.NotNull(resized);
        using var data = SKData.CreateCopy(resized);
        using var codec = SKCodec.Create(data);
        Assert.NotNull(codec);
        Assert.Equal(expected, codec.EncodedFormat);
        Assert.Equal(8, codec.Info.Width);
        Assert.Equal(4, codec.Info.Height);
    }

    [Fact]
    public void ResizeRejectsUnsupportedOutputAndOversizedInput()
    {
        using var original = new SKBitmap(8, 4);
        using var png = original.Encode(SKEncodedImageFormat.Png, 100);
        var source = png.ToArray();

        Assert.Null(ImageConvert.TryResize(source, 2, 2, ImageFormat.Tiff));
        Assert.Null(ImageConvert.TryResize(source, 2, 2, ImageFormat.Png, maximumPixels: 31));
        Assert.Null(ImageConvert.TryResize(new byte[] { 1, 2, 3 }, 2, 2, ImageFormat.WebP));
    }

    [Fact]
    public void RasterizesSvgWithTransparentPaddingAndPixelBudget()
    {
        using var source = new MemoryStream(
            "<svg xmlns='http://www.w3.org/2000/svg' width='12' height='6' viewBox='0 0 12 6'><path fill='#ff0000' d='M0 0h12v6H0z'/></svg>"u8.ToArray());
        var png = SvgRasterizer.Render(source, 32, 32, ImageFormat.Png);
        Assert.NotNull(png);
        using var bitmap = SKBitmap.Decode(png);
        Assert.Equal(32, bitmap.Width);
        Assert.Equal(32, bitmap.Height);
        Assert.Equal(SKColors.Red, bitmap.GetPixel(16, 16));
        Assert.Equal(0, bitmap.GetPixel(16, 0).Alpha);
        Assert.True(source.CanRead);
        source.Position = 0;
        Assert.Null(SvgRasterizer.Render(source, 32, 32, ImageFormat.Png, maximumPixels: 1023));
        Assert.Null(SvgRasterizer.Render(source, 32, 32, ImageFormat.Tiff));
    }

    [Theory]
    [InlineData(ImageFormat.Png, SKEncodedImageFormat.Png)]
    [InlineData(ImageFormat.Jpeg, SKEncodedImageFormat.Jpeg)]
    [InlineData(ImageFormat.WebP, SKEncodedImageFormat.Webp)]
    public void RasterizesSvgToRequestedFormat(ImageFormat output, SKEncodedImageFormat expected)
    {
        using var source = new MemoryStream(
            "<svg xmlns='http://www.w3.org/2000/svg' width='12' height='6' viewBox='0 0 12 6'><path fill='#ff0000' d='M0 0h12v6H0z'/></svg>"u8.ToArray());

        var rendered = SvgRasterizer.Render(source, 32, 16, output);

        Assert.NotNull(rendered);
        using var data = SKData.CreateCopy(rendered);
        using var codec = SKCodec.Create(data);
        Assert.NotNull(codec);
        Assert.Equal(expected, codec.EncodedFormat);
        Assert.Equal(32, codec.Info.Width);
        Assert.Equal(16, codec.Info.Height);
        Assert.True(source.CanRead);
    }
}
