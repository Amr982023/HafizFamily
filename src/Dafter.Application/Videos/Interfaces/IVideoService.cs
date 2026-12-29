using Dafter.Application.Abstractions;

namespace Dafter.Application.Videos.Interfaces;

/// <summary>The one door for a video: it arrives as bytes, it leaves as a file the player can stream.</summary>
public interface IVideoService
{
    Task<StoredVideo> UploadAsync(Guid ownerId, Stream source, string contentType, CancellationToken ct);

    Task<VideoFile?> OpenAsync(Guid id, CancellationToken ct);
}

/// <summary>
/// A player cannot send the login header, so the API mints a short-lived pass for one video and the
/// player carries it in the address instead. The pass names the video and an expiry, and is signed
/// with the same key the login tokens use.
/// </summary>
public interface IVideoTicket
{
    string Create(Guid videoId, DateTimeOffset expiresAt);

    bool Matches(Guid videoId, string? ticket, DateTimeOffset now);
}
