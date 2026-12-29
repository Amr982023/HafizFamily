using Dafter.Application.Common;
using Dafter.Domain.Common;

namespace Dafter.Application.Memories.Interfaces;

/// <summary>One year on the shelf, with what it holds.</summary>
public sealed record YearCount(int Year, int Count, int Photos);

/// <summary>
/// The memories shelf: the list, the years, the archive counts, the photos, the «who is this?» game,
/// and the weekly voice story.
/// </summary>
public interface IMemoriesService
{
    Task<IReadOnlyList<MemoryDto>> ListAsync(Guid viewerId, int? year, int? month, int? day, CancellationToken ct);

    Task<IReadOnlyList<YearCount>> ArchiveAsync(CancellationToken ct);

    Task<IReadOnlyList<int>> YearsAsync(CancellationToken ct);

    Task<IReadOnlyList<GuessGameDto>> GamesAsync(Guid viewerId, CancellationToken ct);

    Task<IReadOnlyList<VoiceStoryDto>> StoriesAsync(CancellationToken ct);

    Task<Result<Guid>> CreateAsync(Guid authorId, int year, int? month, int? day, string title, string body,
        IReadOnlyList<Guid>? imageIds, IReadOnlyList<Guid>? videoIds, CancellationToken ct);

    Task<Result<bool>> EditAsync(Guid actorId, bool isAdmin, Guid memoryId, int year, int? month, int? day,
        string title, string body, IReadOnlyList<Guid>? imageIds, IReadOnlyList<Guid>? videoIds, Guid? coverImageId,
        CancellationToken ct);

    /// <summary>Anyone in the family may put more photos on a memory. The words stay with the writer.</summary>
    Task<Result<bool>> AddImagesAsync(Guid memoryId, IReadOnlyList<Guid> imageIds, CancellationToken ct);

    /// <summary>And more videos, under the same rule: the family adds them, the writer keeps the words.</summary>
    Task<Result<bool>> AddVideosAsync(Guid memoryId, IReadOnlyList<Guid> videoIds, CancellationToken ct);

    Task<Result<Guid>> OpenGameAsync(Guid authorId, Guid imageId, string? hint, CancellationToken ct);

    Task<Result<bool>> GuessAsync(Guid memberId, Guid gameId, string text, CancellationToken ct);

    Task<Result<string>> RevealAsync(Guid actorId, bool isAdmin, Guid gameId, string answer, CancellationToken ct);

    Task<Result<Guid>> AddStoryAsync(Guid speakerId, string weekKey, string title, Guid audioId, int durationSeconds, CancellationToken ct);
}
