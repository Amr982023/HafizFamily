using Dafter.Application.Abstractions;
using Dafter.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Infrastructure.Images;

/// <summary>Image bytes live in the second Neon database, keyed by a random id.</summary>
public sealed class DatabaseImageStore(ImagesDbContext db, IClock clock) : IImageStore
{
    public async Task<Guid> SaveAsync(Guid ownerId, ProcessedImage image, CancellationToken cancellationToken = default)
    {
        var asset = new ImageAsset
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            ContentType = image.ContentType,
            Width = image.Width,
            Height = image.Height,
            Bytes = image.Full,
            ThumbnailBytes = image.Thumbnail,
            CreatedAt = clock.UtcNow
        };

        db.Images.Add(asset);
        await db.SaveChangesAsync(cancellationToken);
        return asset.Id;
    }

    public async Task<StoredImage?> ReadAsync(Guid id, bool thumbnail, CancellationToken cancellationToken = default)
    {
        var asset = await db.Images.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new { x.Bytes, x.ThumbnailBytes, x.ContentType, x.CreatedAt })
            .FirstOrDefaultAsync(cancellationToken);

        if (asset is null) return null;
        return new StoredImage(thumbnail ? asset.ThumbnailBytes : asset.Bytes, asset.ContentType, asset.CreatedAt);
    }
}
