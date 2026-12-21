using SkiaSharp;
using SkyCD.Media.Imaging.Icons;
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

    [Theory]
    [InlineData("pdf", 16)]
    [InlineData(".ZIP", 32)]
    [InlineData("unknown", 24)]
    public void RendersFileTypeAtRequestedSize(string extension, int size)
    {
        using var bitmap = SKBitmap.Decode(FileTypeIconRenderer.RenderFileType(extension, size));
        Assert.NotNull(bitmap);
        Assert.Equal(size, bitmap.Width);
        Assert.Equal(size, bitmap.Height);
    }

    [Fact]
    public void RendersInstallerAndArchiveAsDistinctImages()
    {
        var installer = FileTypeIconRenderer.RenderInstallationPackage();
        var archive = FileTypeIconRenderer.RenderFileType("zip");
        Assert.NotNull(installer);
        Assert.NotNull(archive);
        Assert.NotEqual(installer, archive);
    }
}
