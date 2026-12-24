using Dafter.Application.Abstractions;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;

namespace Dafter.Infrastructure.Images;

/// <summary>
/// Decode, auto-orient, drop metadata (EXIF carries GPS), resize to at most 1600px wide,
/// encode WebP. The upload is never stored as it arrived: it is re-encoded from pixels.
/// </summary>
public sealed class ImageSharpProcessor : IImageProcessor
{
    private const int MaxWidth = 1600;
    private const int ThumbWidth = 400;
    private static readonly WebpEncoder Encoder = new() { Quality = 80 };

    public async Task<ProcessedImage> ProcessAsync(Stream source, CancellationToken cancellationToken = default)
    {
        using var image = await Image.LoadAsync(source, cancellationToken);
        image.Mutate(x => x.AutoOrient());

        image.Metadata.ExifProfile = null;
        image.Metadata.IptcProfile = null;
        image.Metadata.XmpProfile = null;

        if (image.Width > MaxWidth)
            image.Mutate(x => x.Resize(MaxWidth, 0, KnownResamplers.Lanczos3));

        var (width, height) = (image.Width, image.Height);

        await using var full = new MemoryStream();
        await image.SaveAsWebpAsync(full, Encoder, cancellationToken);

        using var thumbImage = image.Clone(x => x.Resize(Math.Min(ThumbWidth, image.Width), 0, KnownResamplers.Lanczos3));
        thumbImage.Metadata.ExifProfile = null;
        await using var thumb = new MemoryStream();
        await thumbImage.SaveAsWebpAsync(thumb, Encoder, cancellationToken);

        return new ProcessedImage(full.ToArray(), thumb.ToArray(), width, height, "image/webp");
    }
}
