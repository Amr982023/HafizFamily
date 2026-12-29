using Dafter.Application.Abstractions;
using Dafter.Application.Videos.Interfaces;

namespace Dafter.Application.Videos;

/// <summary>The video pipeline in one place. The API layer never touches the store directly.</summary>
public sealed class VideoService(IVideoStore store) : IVideoService
{
    public Task<StoredVideo> UploadAsync(Guid ownerId, Stream source, string contentType, CancellationToken ct) =>
        store.SaveAsync(ownerId, source, contentType, ct);

    public Task<VideoFile?> OpenAsync(Guid id, CancellationToken ct) => store.OpenAsync(id, ct);
}
