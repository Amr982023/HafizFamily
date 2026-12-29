namespace Dafter.Application.Abstractions;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public interface IOtpService
{
    /// <summary>Returns the plaintext code to email and the hash to store. Never store the plaintext.</summary>
    (string Code, string Hash) Generate();
    string Hash(string code);
    bool Matches(string code, string hash);
}

public interface IEmailSender
{
    Task SendAsync(string to, string subject, string body, CancellationToken cancellationToken = default);
}

public interface ICacheService
{
    /// <summary>
    /// Reads through the cache. A cache failure or a miss runs the factory against the
    /// database: the cache can never turn a working request into an error, and it can
    /// never serve an empty value in place of a real one.
    /// </summary>
    Task<T?> GetOrCreateAsync<T>(string key, Func<CancellationToken, Task<T?>> factory,
        TimeSpan? ttl = null, CancellationToken cancellationToken = default) where T : class;

    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
}

public interface IImageProcessor
{
    /// <summary>Decodes, auto-orients, strips metadata, resizes to at most 1600px wide and encodes WebP.</summary>
    Task<ProcessedImage> ProcessAsync(Stream source, CancellationToken cancellationToken = default);
}

public sealed record ProcessedImage(byte[] Full, byte[] Thumbnail, int Width, int Height, string ContentType);

public interface IImageStore
{
    Task<Guid> SaveAsync(Guid ownerId, ProcessedImage image, CancellationToken cancellationToken = default);
    Task<StoredImage?> ReadAsync(Guid id, bool thumbnail, CancellationToken cancellationToken = default);
}

public sealed record StoredImage(byte[] Bytes, string ContentType, DateTimeOffset CreatedAt);

/// <summary>
/// Where a video's bytes live. A video is far too big for the image database, so it is kept on the
/// server's own disk, one file per id, and the database only remembers which memory it belongs to.
/// </summary>
public interface IVideoStore
{
    /// <summary>Keeps the upload as it arrived, under a new id. Videos are not re-encoded here.</summary>
    Task<StoredVideo> SaveAsync(Guid ownerId, Stream source, string contentType, CancellationToken cancellationToken = default);

    /// <summary>The stored file for playback, or null when there is nothing under that id.</summary>
    Task<VideoFile?> OpenAsync(Guid id, CancellationToken cancellationToken = default);
}

public sealed record StoredVideo(Guid Id, long Bytes, string ContentType);

/// <summary>One video on disk: where it is, what it is, how big, and when it landed.</summary>
public sealed record VideoFile(string Path, string ContentType, long Bytes, DateTimeOffset CreatedAt);

public sealed record TokenPair(string AccessToken, DateTimeOffset AccessExpiresAt, string RefreshToken, DateTimeOffset RefreshExpiresAt);

public interface ITokenIssuer
{
    TokenPair Issue(Guid memberId, string email, string role, string refreshToken);
    string CreateRefreshToken();
    string HashRefreshToken(string token);
}
