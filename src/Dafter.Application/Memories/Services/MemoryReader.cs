using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Application.Memories.Interfaces;
using Dafter.Domain.Common;
using Dafter.Domain.Memories;

namespace Dafter.Application.Memories;

public sealed class MemoryReader(IUnitOfWork unitOfWork) : IMemoryReader
{
    public async Task<IReadOnlyList<MemoryDto>> ListAsync(Guid viewerId, int? year, int? month, int? day, CancellationToken ct)
    {
        var rows = await unitOfWork.Memories.ListAsync(viewerId, year, month, day, ct);
        return rows.Select(m => new MemoryDto(m.Id, m.Year, m.Month, m.Day, m.Title, m.Body, m.CreatedByName,
            m.ImageIds, m.CreatedAt, m.Likes, m.LikedByMe, m.Comments, m.Mine, m.CoverImageId)).ToList();
    }

    public sealed record YearCount(int Year, int Count, int Photos);

    public async Task<IReadOnlyList<YearCount>> ArchiveAsync(CancellationToken ct)
    {
        var rows = await unitOfWork.Memories.ArchiveAsync(ct);
        return rows.Select(r => new YearCount(r.Year, r.Count, r.Photos)).ToList();
    }

    public async Task<IReadOnlyList<int>> YearsAsync(CancellationToken ct) =>
        await unitOfWork.Memories.YearsAsync(ct);

    public async Task<IReadOnlyList<GuessGameDto>> GamesAsync(Guid viewerId, CancellationToken ct)
    {
        var rows = await unitOfWork.Memories.GamesAsync(viewerId, ct);
        return rows.Select(g => new GuessGameDto(g.Id, g.ImageId, g.Hint, g.GuessCount, g.Answer, g.Revealed, g.Mine)).ToList();
    }

    public async Task<IReadOnlyList<VoiceStoryDto>> StoriesAsync(CancellationToken ct)
    {
        var rows = await unitOfWork.Memories.StoriesAsync(ct);
        return rows.Select(s => new VoiceStoryDto(s.Id, s.WeekKey, s.Title, s.SpeakerName, s.AudioId, s.DurationSeconds)).ToList();
    }
}
