using Dafter.Application.Abstractions;

namespace Dafter.Application.Images.Interfaces;

/// <summary>The one door for a photo: it arrives as bytes, it leaves as a processed image or a stored one.</summary>
public interface IImageService
{
    Task<StoredImageResult> UploadAsync(Guid ownerId, Stream source, CancellationToken ct);

    Task<StoredImage?> ReadAsync(Guid id, bool thumbnail, CancellationToken ct);
}

public sealed record StoredImageResult(Guid Id, int Width, int Height);
