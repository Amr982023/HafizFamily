using Dafter.Application.Abstractions;
using SkiaSharp;

namespace Dafter.Infrastructure.Images;

/// <summary>
/// Decode, orient, resize, re-encode as WebP. The upload is never stored as it arrived:
/// the output is built from pixels, so no EXIF, no GPS and no embedded payload survives.
/// Guards before decode: known format only, and a hard pixel ceiling.
/// </summary>
public sealed class SkiaImageProcessor : IImageProcessor
{
    private const int MaxWidth = 1600;
    private const int ThumbWidth = 400;
    private const int Quality = 80;
    private const long MaxPixels = 60_000_000; // 60 MP, well above any phone camera

    public Task<ProcessedImage> ProcessAsync(Stream source, CancellationToken cancellationToken = default)
    {
        using var buffer = new MemoryStream();
        source.CopyTo(buffer);
        cancellationToken.ThrowIfCancellationRequested();

        var bytes = buffer.ToArray();
        using var codec = SKCodec.Create(new SKMemoryStream(bytes))
            ?? throw new InvalidDataException("unsupported_image");

        var info = codec.Info;
        if (info.Width <= 0 || info.Height <= 0) throw new InvalidDataException("corrupt_image");
        if ((long)info.Width * info.Height > MaxPixels) throw new InvalidDataException("image_too_large");

        using var decoded = SKBitmap.Decode(bytes) ?? throw new InvalidDataException("corrupt_image");
        using var oriented = ApplyOrientation(decoded, codec.EncodedOrigin);

        var fullWidth = Math.Min(MaxWidth, oriented.Width);
        var fullHeight = Scale(oriented.Height, oriented.Width, fullWidth);
        using var full = Resize(oriented, fullWidth, fullHeight);

        var thumbWidth = Math.Min(ThumbWidth, oriented.Width);
        var thumbHeight = Scale(oriented.Height, oriented.Width, thumbWidth);
        using var thumb = Resize(oriented, thumbWidth, thumbHeight);

        return Task.FromResult(new ProcessedImage(
            Encode(full), Encode(thumb), full.Width, full.Height, "image/webp"));
    }

    private static int Scale(int height, int width, int targetWidth) =>
        Math.Max(1, (int)Math.Round(height * (targetWidth / (double)width)));

    private static SKBitmap Resize(SKBitmap source, int width, int height)
    {
        if (source.Width == width && source.Height == height) return source.Copy();
        var resized = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(resized);
        using var paint = new SKPaint { IsAntialias = true };
        canvas.DrawBitmap(source, new SKRect(0, 0, width, height), paint);
        canvas.Flush();
        return resized;
    }

    private static SKBitmap ApplyOrientation(SKBitmap source, SKEncodedOrigin origin)
    {
        if (origin is SKEncodedOrigin.TopLeft or SKEncodedOrigin.Default) return source.Copy();

        var swap = origin is SKEncodedOrigin.RightTop or SKEncodedOrigin.LeftBottom;
        var width = swap ? source.Height : source.Width;
        var height = swap ? source.Width : source.Height;

        var result = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(result);
        canvas.Translate(width / 2f, height / 2f);

        var degrees = origin switch
        {
            SKEncodedOrigin.RightTop => 90f,
            SKEncodedOrigin.BottomRight => 180f,
            SKEncodedOrigin.LeftBottom => 270f,
            _ => 0f
        };

        canvas.RotateDegrees(degrees);
        if (origin is SKEncodedOrigin.TopRight or SKEncodedOrigin.BottomLeft) canvas.Scale(-1, 1);
        canvas.Translate(-source.Width / 2f, -source.Height / 2f);
        canvas.DrawBitmap(source, 0, 0);
        canvas.Flush();
        return result;
    }

    private static byte[] Encode(SKBitmap bitmap)
    {
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Webp, Quality)
            ?? throw new InvalidOperationException("webp_encode_failed");
        return data.ToArray();
    }
}
