using SkiaSharp;
using Xunit;

namespace SkyCD.Media.Imaging.Tests;

public sealed class PngTranscoderTests
{
    [Fact]
    public void ConvertsKeepingDimensionsAndAlpha()
    {
        using var original = new SKBitmap(8, 4);
        original.Erase(SKColors.Transparent);
        using var webp = original.Encode(SKEncodedImageFormat.Webp, 100);

        var png = PngTranscoder.TryConvert(webp.ToArray(), 32);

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
        Assert.Null(PngTranscoder.TryConvert(png.ToArray(), 31));
    }
}
