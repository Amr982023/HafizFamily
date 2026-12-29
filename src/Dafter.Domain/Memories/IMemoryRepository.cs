namespace Dafter.Domain.Memories;

/// <summary>One memory as the shelf lists it: the words, who wrote them, and the photos beside them.</summary>
public sealed record MemoryRow(Guid Id, int Year, int? Month, int? Day, string Title, string Body, string CreatedByName,
    IReadOnlyList<Guid> ImageIds, IReadOnlyList<Guid> VideoIds, DateTimeOffset CreatedAt, int Likes, bool LikedByMe,
    int Comments, bool Mine, Guid? CoverImageId);

/// <summary>One year on the shelf, with what it holds.</summary>
public sealed record YearCountRow(int Year, int Count, int Photos);

public sealed record GuessGameRow(Guid Id, Guid ImageId, string? Hint, int GuessCount, string? Answer, bool Revealed, bool Mine);

public sealed record VoiceStoryRow(Guid Id, string WeekKey, string Title, string SpeakerName, Guid AudioId, int DurationSeconds);

public interface IMemoryRepository : Common.IRepository<Memory>
{
    Task<IReadOnlyList<MemoryRow>> ListAsync(Guid viewerId, int? year, int? month, int? day, CancellationToken ct);

    Task<IReadOnlyList<YearCountRow>> ArchiveAsync(CancellationToken ct);

    Task<IReadOnlyList<int>> YearsAsync(CancellationToken ct);

    Task<IReadOnlyList<GuessGameRow>> GamesAsync(Guid viewerId, CancellationToken ct);

    Task<IReadOnlyList<VoiceStoryRow>> StoriesAsync(CancellationToken ct);

    Task<Memory?> FindMemoryAsync(Guid memoryId, CancellationToken ct);

    Task AddMemoryAsync(Memory memory, CancellationToken ct);

    Task AddImagesAsync(IReadOnlyList<MemoryImage> images, CancellationToken ct);

    Task AddVideosAsync(IReadOnlyList<MemoryVideo> videos, CancellationToken ct);

    Task<IReadOnlyList<MemoryVideo>> VideosAsync(Guid memoryId, CancellationToken ct);

    void RemoveVideos(IEnumerable<MemoryVideo> videos);

    Task<IReadOnlyList<MemoryImage>> ImagesAsync(Guid memoryId, CancellationToken ct);

    void RemoveImages(IEnumerable<MemoryImage> images);

    Task<GuessGame?> FindGameAsync(Guid gameId, CancellationToken ct);

    Task AddGameAsync(GuessGame game, CancellationToken ct);

    void UpdateGame(GuessGame game);

    Task<bool> HasGuessedAsync(Guid gameId, Guid memberId, CancellationToken ct);

    Task AddGuessAsync(Guess guess, CancellationToken ct);

    Task<bool> AnyStoryInWeekAsync(string weekKey, CancellationToken ct);

    Task AddStoryAsync(VoiceStory story, CancellationToken ct);
}
