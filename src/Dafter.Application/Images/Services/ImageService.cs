using Dafter.Application.Abstractions;
using Dafter.Application.Images.Interfaces;

namespace Dafter.Application.Images;

/// <summary>
/// The photo pipeline in one place: the processor decodes, straightens, strips metadata and resizes,
/// the store keeps the bytes in their own database. The API layer never talks to either directly.
/// </summary>
public sealed class ImageService(IImageProcessor processor, IImageStore store) : IImageService
{
    public async Task<StoredImageResult> UploadAsync(Guid ownerId, Stream source, CancellationToken ct)
    {
        var processed = await processor.ProcessAsync(source, ct);
        var id = await store.SaveAsync(ownerId, processed, ct);
        return new StoredImageResult(id, processed.Width, processed.Height);
    }

    public Task<StoredImage?> ReadAsync(Guid id, bool thumbnail, CancellationToken ct) =>
        store.ReadAsync(id, thumbnail, ct);
}
