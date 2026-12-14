using System.Threading;
using SkiaSharp;
using SkyCD.Media.Imaging.Exceptions;
using Xunit;

namespace SkyCD.Media.Imaging.Tests.Covers;

public sealed class CoverImageRendererTests
{
    [Theory]
    [InlineData(4, 4, 2)]
    [InlineData(16, 8, 4)]
    public void CoverRendersAnOpaqueJpegWithoutUpscaling(int maximumDimension, int width, int height)
    {
        var encoded = CoverImageRenderer.Render(
            CreateTransparentPng(), maximumDimension, 32, 90, "the cover", CancellationToken.None);

        using var data = SKData.CreateCopy(encoded);
        using var codec = SKCodec.Create(data);
        Assert.Equal(SKEncodedImageFormat.Jpeg, codec.EncodedFormat);
        using var bitmap = SKBitmap.Decode(codec);
        Assert.Equal(width, bitmap.Width);
        Assert.Equal(height, bitmap.Height);
        Assert.Equal(SKColors.White, bitmap.GetPixel(0, 0));
    }

    [Fact]
    public void CoverRejectsDimensionsAboveItsPixelLimit()
    {
        var exception = Assert.Throws<ImagePixelLimitExceededException>(() => CoverImageRenderer.Render(
            CreateTransparentPng(), 4, 31, 90, "the cover", CancellationToken.None));

        Assert.Equal("the cover decodes to 8x4, above the pixel bound", exception.Message);
    }

    [Fact]
    public void CoverRejectsAnUnrecognizedImageContainer()
    {
        var exception = Assert.Throws<UnrecognizedImageContainerException>(() => CoverImageRenderer.Render(
            [1, 2, 3], 4, 32, 90, "the page", CancellationToken.None));

        Assert.Equal("the page is not a recognized image container", exception.Message);
    }

    private static byte[] CreateTransparentPng()
    {
        using var surface = SKSurface.Create(new SKImageInfo(8, 4));
        surface.Canvas.Clear(SKColors.Transparent);
        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}
