using System.IO;
using BitMiracle.LibTiff.Classic;
using SkiaSharp;
using SkyCD.Media.Imaging.Conversion;
using Xunit;

namespace SkyCD.Media.Imaging.Tests.Conversion;

public sealed class ConvertTests
{
    [Fact]
    public void ConvertsKeepingDimensionsAndAlpha()
    {
        using var original = new SKBitmap(8, 4);
        original.Erase(SKColors.Transparent);
        using var webp = original.Encode(SKEncodedImageFormat.Webp, 100);

        var png = Convert.TryConvert(webp.ToArray(), ImageFormat.WebP, ImageFormat.Png);

        Assert.NotNull(png);
        using var result = SKBitmap.Decode(png);
        Assert.Equal(8, result.Width);
        Assert.Equal(4, result.Height);
        Assert.Equal(0, result.GetPixel(0, 0).Alpha);
    }

    [Fact]
    public void RejectsImagesOutsideThePixelLimit()
    {
        using var original = new SKBitmap(8, 4);
        using var png = original.Encode(SKEncodedImageFormat.Png, 100);
        Assert.Null(Convert.TryConvert(png.ToArray(), ImageFormat.Png, ImageFormat.Png, 31));
    }

    [Fact]
    public void ConvertsTiffKeepingRowOrderAndAlpha()
    {
        var tiff = CreateTiff();

        var png = Convert.TryConvert(tiff, ImageFormat.Tiff, ImageFormat.Png, 4);

        Assert.NotNull(png);
        using var bitmap = SKBitmap.Decode(png);
        Assert.Equal(2, bitmap.Width);
        Assert.Equal(2, bitmap.Height);
        Assert.Equal(SKColors.Red, bitmap.GetPixel(0, 0));
        Assert.Equal(SKColors.Blue, bitmap.GetPixel(0, 1));
        Assert.Equal(new SKColor(0, 255, 0, 128), bitmap.GetPixel(1, 0));
        Assert.Null(Convert.TryConvert(tiff, ImageFormat.Tiff, ImageFormat.Png, 3));
    }

    [Theory]
    [InlineData(ImageFormat.Png, SKEncodedImageFormat.Png)]
    [InlineData(ImageFormat.Jpeg, SKEncodedImageFormat.Jpeg)]
    [InlineData(ImageFormat.WebP, SKEncodedImageFormat.Webp)]
    public void ConvertsToRequestedFormat(ImageFormat output, SKEncodedImageFormat expected)
    {
        var bytes = Convert.TryConvert(CreateTiff(), ImageFormat.Tiff, output, 4);

        Assert.NotNull(bytes);
        using var data = SKData.CreateCopy(bytes);
        using var codec = SKCodec.Create(data);
        Assert.NotNull(codec);
        Assert.Equal(expected, codec.EncodedFormat);
        Assert.Equal(2, codec.Info.Width);
        Assert.Equal(2, codec.Info.Height);
    }

    [Fact]
    public void RejectsMismatchedInputAndUnsupportedOutput()
    {
        using var bitmap = new SKBitmap(2, 2);
        using var png = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        var data = png.ToArray();

        Assert.Null(Convert.TryConvert(data, ImageFormat.Jpeg, ImageFormat.Png, 4));
        Assert.Null(Convert.TryConvert(data, ImageFormat.Tiff, ImageFormat.Png, 4));
        Assert.Null(Convert.TryConvert(data, ImageFormat.Png, ImageFormat.Tiff, 4));
    }

    private static byte[] CreateTiff()
    {
        using var stream = new MemoryStream();
        using (var tiff = Tiff.ClientOpen("fixture", "w", stream, new TiffStream()))
        {
            tiff.SetField(TiffTag.IMAGEWIDTH, 2);
            tiff.SetField(TiffTag.IMAGELENGTH, 2);
            tiff.SetField(TiffTag.BITSPERSAMPLE, 8);
            tiff.SetField(TiffTag.SAMPLESPERPIXEL, 4);
            tiff.SetField(TiffTag.PHOTOMETRIC, Photometric.RGB);
            tiff.SetField(TiffTag.PLANARCONFIG, PlanarConfig.CONTIG);
            tiff.SetField(TiffTag.ORIENTATION, Orientation.TOPLEFT);
            tiff.SetField(TiffTag.ROWSPERSTRIP, 2);
            tiff.SetField(TiffTag.EXTRASAMPLES, 1, new short[] { (short)ExtraSample.UNASSALPHA });
            Assert.True(tiff.WriteScanline([255, 0, 0, 255, 0, 255, 0, 128], 0));
            Assert.True(tiff.WriteScanline([0, 0, 255, 255, 0, 0, 0, 0], 1));
        }

        return stream.ToArray();
    }
}
