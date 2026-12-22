using System.Linq;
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
    [InlineData("docx", 16)]
    [InlineData("xlsx", 16)]
    [InlineData("pptx", 16)]
    [InlineData("cs", 16)]
    [InlineData("js", 16)]
    [InlineData("java", 16)]
    [InlineData("css", 16)]
    [InlineData("json", 16)]
    [InlineData("py", 16)]
    [InlineData("mp3", 16)]
    [InlineData("mp4", 16)]
    [InlineData("png", 16)]
    [InlineData("iso", 16)]
    [InlineData("exe", 16)]
    [InlineData("msi", 16)]
    [InlineData("dll", 16)]
    [InlineData("db", 16)]
    [InlineData("ttf", 16)]
    [InlineData("log", 16)]
    [InlineData("readme", 16)]
    [InlineData("fs", 16)]
    [InlineData("vb", 16)]
    [InlineData("ts", 16)]
    [InlineData("html", 16)]
    [InlineData("xml", 16)]
    [InlineData("sass", 16)]
    [InlineData("yaml", 16)]
    [InlineData("toml", 16)]
    [InlineData("php", 16)]
    [InlineData("swift", 16)]
    [InlineData("rb", 16)]
    [InlineData("go", 16)]
    [InlineData("rs", 16)]
    [InlineData("sh", 16)]
    public void RendersFileTypeAtRequestedSize(string extension, int size)
    {
        using var bitmap = SKBitmap.Decode(FileTypeIconRenderer.RenderFileType(extension, size));
        Assert.NotNull(bitmap);
        Assert.Equal(size, bitmap.Width);
        Assert.Equal(size, bitmap.Height);
        Assert.Contains(bitmap.Pixels, pixel => pixel.Alpha > 0);
    }

    [Fact]
    public void RendersDistinctFileTypeArtwork()
    {
        string[] extensions = ["pdf", "docx", "xlsx", "mp3", "mp4", "png", "cs", "exe", "zip", "unknown"];
        var images = extensions.Select(extension => FileTypeIconRenderer.RenderFileType(extension)).ToArray();
        Assert.All(images, image => Assert.NotNull(image));
        Assert.Equal(images.Length, images.Select(image => System.Convert.ToBase64String(image!)).Distinct().Count());
        Assert.Equal(FileTypeIconRenderer.RenderFileType("zip"), FileTypeIconRenderer.RenderFileType(" .ZIP "));
    }

    [Fact]
    public void RendersInstallerAndArchiveAsDistinctImages()
    {
        var installer = FileTypeIconRenderer.RenderInstallationPackage();
        var archive = FileTypeIconRenderer.RenderFileType("zip");
        Assert.NotNull(installer);
        Assert.NotNull(archive);
        Assert.False(installer.SequenceEqual(archive));
        using var bitmap = SKBitmap.Decode(installer);
        Assert.Contains(bitmap.Pixels, pixel => pixel.Alpha > 0);
        Assert.Equal(installer, FileTypeIconRenderer.RenderFileType("msi"));
    }
}
