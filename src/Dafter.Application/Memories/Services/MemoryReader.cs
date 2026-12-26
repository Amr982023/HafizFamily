using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Memories;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Memories.Interfaces;

namespace Dafter.Application.Memories;

public sealed class MemoryReader(IAppDbContext db) : IMemoryReader
{
    public async Task<IReadOnlyList<MemoryDto>> ListAsync(Guid viewerId, int? year, int? month, int? day, CancellationToken ct)
    {
        var query = db.Memories.Where(m => m.DeletedAt == null);
        if (year is not null) query = query.Where(m => m.Year == year);
        // A memory that only knows its year belongs to that year and to no month or day, so these
        // two filters never catch it.
        if (month is not null) query = query.Where(m => m.Month == month);
        if (day is not null) query = query.Where(m => m.Day == day);

        return await query.OrderByDescending(m => m.Year).ThenByDescending(m => m.Month ?? 0)
            .ThenByDescending(m => m.Day ?? 0).ThenByDescending(m => m.CreatedAt)
            .Select(m => new MemoryDto(m.Id, m.Year, m.Month, m.Day, m.Title, m.Body,
                db.Members.Where(x => x.Id == m.CreatedById).Select(x => x.FullName).FirstOrDefault() ?? "",
                db.MemoryImages.Where(i => i.MemoryId == m.Id).OrderBy(i => i.Position).Select(i => i.ImageId).ToList(),
                m.CreatedAt,
                db.Reactions.Count(r => r.Target == Dafter.Domain.Feed.ReactionTarget.Memory && r.TargetId == m.Id),
                db.Reactions.Any(r => r.Target == Dafter.Domain.Feed.ReactionTarget.Memory && r.TargetId == m.Id && r.MemberId == viewerId),
                db.Comments.Count(c => c.Target == Dafter.Domain.Feed.EngagementTarget.Memory && c.TargetId == m.Id),
                m.CreatedById == viewerId,
                m.CoverImageId))
            .ToListAsync(ct);
    }

    public sealed record YearCount(int Year, int Count, int Photos);

    /// <summary>The shelf's years, with how many memories and photos each one holds. Two plain
    /// queries joined in memory, because a count nested inside a group is a shape that can fail
    /// to translate and leave the whole archive empty.</summary>
    public async Task<IReadOnlyList<YearCount>> ArchiveAsync(CancellationToken ct)
    {
        var counts = await db.Memories.Where(m => m.DeletedAt == null)
            .GroupBy(m => m.Year)
            .Select(g => new { Year = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var photoCounts = await (from image in db.MemoryImages
                                 join memory in db.Memories on image.MemoryId equals memory.Id
                                 where memory.DeletedAt == null
                                 group image by memory.Year
                                 into byYear
                                 select new { Year = byYear.Key, Photos = byYear.Count() })
            .ToListAsync(ct);

        var photos = photoCounts.ToDictionary(x => x.Year, x => x.Photos);
        return counts
            .OrderByDescending(x => x.Year)
            .Select(x => new YearCount(x.Year, x.Count, photos.TryGetValue(x.Year, out var inYear) ? inYear : 0))
            .ToList();
    }

    public async Task<IReadOnlyList<int>> YearsAsync(CancellationToken ct) =>
        await db.Memories.Where(m => m.DeletedAt == null).Select(m => m.Year).Distinct().OrderByDescending(y => y).ToListAsync(ct);

    public async Task<IReadOnlyList<GuessGameDto>> GamesAsync(Guid viewerId, CancellationToken ct) =>
        await db.GuessGames.OrderByDescending(g => g.OpenedAt).Take(20)
            .Select(g => new GuessGameDto(g.Id, g.ImageId, g.Hint,
                db.Guesses.Count(x => x.GameId == g.Id), g.RevealedAt == null ? null : g.Answer,
                g.RevealedAt != null, g.CreatedById == viewerId))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<VoiceStoryDto>> StoriesAsync(CancellationToken ct) =>
        await db.VoiceStories.OrderByDescending(s => s.WeekKey)
            .Select(s => new VoiceStoryDto(s.Id, s.WeekKey, s.Title,
                db.Members.Where(m => m.Id == s.SpeakerId).Select(m => m.FullName).FirstOrDefault() ?? "",
                s.AudioId, s.DurationSeconds))
            .ToListAsync(ct);
}
