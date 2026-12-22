using System.IO;
using SkiaSharp;
using SkyCD.Media.Imaging.Rendering;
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
        var output = ImageConvert.TryResizeToPng(png.ToArray(), 8, 4, nearestNeighbor: true);
        Assert.NotNull(output);
        using var bitmap = SKBitmap.Decode(output);
        Assert.Equal(8, bitmap.Width);
        Assert.Equal(4, bitmap.Height);
        Assert.Equal(SKColors.Red, bitmap.GetPixel(7, 3));
        Assert.Null(ImageConvert.TryResizeToPng(png.ToArray(), 8, 4, maximumPixels: 31));
    }

    [Fact]
    public void RasterizesSvgWithTransparentPaddingAndPixelBudget()
    {
        using var source = new MemoryStream(
            "<svg xmlns='http://www.w3.org/2000/svg' width='12' height='6' viewBox='0 0 12 6'><path fill='#ff0000' d='M0 0h12v6H0z'/></svg>"u8.ToArray());
        var png = SvgRasterizer.RenderPng(source, 32, 32);
        Assert.NotNull(png);
        using var bitmap = SKBitmap.Decode(png);
        Assert.Equal(32, bitmap.Width);
        Assert.Equal(32, bitmap.Height);
        Assert.Equal(SKColors.Red, bitmap.GetPixel(16, 16));
        Assert.Equal(0, bitmap.GetPixel(16, 0).Alpha);
        Assert.True(source.CanRead);
        source.Position = 0;
        Assert.Null(SvgRasterizer.RenderPng(source, 32, 32, maximumPixels: 1023));
    }
}
