using Dafter.Infrastructure.Images;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace Dafter.UnitTests;

public sealed class ImageProcessorTests
{
    [Fact]
    public async Task A_large_upload_comes_back_as_webp_capped_at_1600_with_a_400_thumbnail()
    {
        using var source = new Image<Rgba32>(2400, 1200);
        await using var input = new MemoryStream();
        await source.SaveAsJpegAsync(input);
        input.Position = 0;

        var result = await new ImageSharpProcessor().ProcessAsync(input);

        Assert.Equal("image/webp", result.ContentType);
        Assert.Equal(1600, result.Width);
        Assert.Equal(800, result.Height);

        using var full = Image.Load(result.Full);
        Assert.Equal(1600, full.Width);
        Assert.Equal("webp", Image.DetectFormat(result.Full).Name.ToLowerInvariant());

        using var thumb = Image.Load(result.Thumbnail);
        Assert.Equal(400, thumb.Width);
        Assert.Equal(200, thumb.Height);
        Assert.Null(full.Metadata.ExifProfile);
    }

    [Fact]
    public async Task A_small_upload_is_not_upscaled()
    {
        using var source = new Image<Rgba32>(300, 200);
        await using var input = new MemoryStream();
        await source.SaveAsPngAsync(input);
        input.Position = 0;

        var result = await new ImageSharpProcessor().ProcessAsync(input);

        Assert.Equal(300, result.Width);
        Assert.Equal(200, result.Height);
        using var thumb = Image.Load(result.Thumbnail);
        Assert.Equal(300, thumb.Width);
    }
}
