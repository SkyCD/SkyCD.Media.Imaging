using SkiaSharp;
using Xunit;

namespace SkyCD.Media.Imaging.Tests.Documents;

public sealed class DocumentThumbnailRendererTests
{
    [Fact]
    public void DocumentRendersStyledTextAsPngAndCountsExplicitLineBreaksCorrectly()
    {
        using var page = DocumentThumbnailRenderer.TryCreate(200);
        Assert.NotNull(page);
        Assert.Null(page.EncodePng());
        Assert.True(page.TryDrawText("One two\nThree", DocumentTextStyle.Bold));
        Assert.Equal(11, page.DrawnCharacters);

        var encoded = page.EncodePng();
        Assert.NotNull(encoded);
        using var data = SKData.CreateCopy(encoded);
        using var codec = SKCodec.Create(data);
        Assert.Equal(SKEncodedImageFormat.Png, codec.EncodedFormat);
        Assert.Equal(200, codec.Info.Width);
        Assert.Equal(283, codec.Info.Height);
    }
}
