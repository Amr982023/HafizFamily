using Dafter.Infrastructure.Images;
using SkiaSharp;

namespace Dafter.UnitTests;

public sealed class ImageProcessorTests
{
    private static byte[] MakeImage(int width, int height, SKEncodedImageFormat format)
    {
        using var bitmap = new SKBitmap(new SKImageInfo(width, height));
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(new SKColor(200, 120, 80));
        canvas.Flush();
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(format, 90);
        return data.ToArray();
    }

    private static (int Width, int Height, SKEncodedImageFormat Format) Inspect(byte[] bytes)
    {
        using var codec = SKCodec.Create(new SKMemoryStream(bytes));
        return (codec.Info.Width, codec.Info.Height, codec.EncodedFormat);
    }

    [Fact]
    public async Task A_large_upload_comes_back_as_webp_capped_at_1600_with_a_400_thumbnail()
    {
        var jpeg = MakeImage(2400, 1200, SKEncodedImageFormat.Jpeg);
        using var input = new MemoryStream(jpeg);

        var result = await new SkiaImageProcessor().ProcessAsync(input);

        Assert.Equal("image/webp", result.ContentType);
        Assert.Equal(1600, result.Width);
        Assert.Equal(800, result.Height);

        var full = Inspect(result.Full);
        Assert.Equal(1600, full.Width);
        Assert.Equal(SKEncodedImageFormat.Webp, full.Format);

        var thumb = Inspect(result.Thumbnail);
        Assert.Equal(400, thumb.Width);
        Assert.Equal(200, thumb.Height);
    }

    [Fact]
    public async Task A_small_upload_is_not_upscaled()
    {
        var png = MakeImage(300, 200, SKEncodedImageFormat.Png);
        using var input = new MemoryStream(png);

        var result = await new SkiaImageProcessor().ProcessAsync(input);

        Assert.Equal(300, result.Width);
        Assert.Equal(200, result.Height);
        Assert.Equal(300, Inspect(result.Thumbnail).Width);
    }

    [Fact]
    public async Task Garbage_is_rejected_before_it_reaches_the_decoder()
    {
        using var input = new MemoryStream("not an image at all"u8.ToArray());
        await Assert.ThrowsAsync<InvalidDataException>(() => new SkiaImageProcessor().ProcessAsync(input));
    }
}
