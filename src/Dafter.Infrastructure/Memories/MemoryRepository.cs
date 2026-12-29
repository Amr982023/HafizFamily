using Dafter.Domain.Feed;
using Dafter.Domain.Memories;
using Dafter.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Infrastructure.Memories;

public sealed class MemoryRepository(AppDbContext db) : GenericRepository<Memory>(db), IMemoryRepository
{
    public async Task<IReadOnlyList<MemoryRow>> ListAsync(Guid viewerId, int? year, int? month, int? day, CancellationToken ct)
    {
        var query = db.Memories.Where(m => m.DeletedAt == null);
        if (year is not null) query = query.Where(m => m.Year == year);
        // A memory that only knows its year belongs to that year and to no month or day, so these
        // two filters never catch it.
        if (month is not null) query = query.Where(m => m.Month == month);
        if (day is not null) query = query.Where(m => m.Day == day);

        return await query.OrderByDescending(m => m.Year).ThenByDescending(m => m.Month ?? 0)
            .ThenByDescending(m => m.Day ?? 0).ThenByDescending(m => m.CreatedAt)
            .Select(m => new MemoryRow(m.Id, m.Year, m.Month, m.Day, m.Title, m.Body,
                db.Members.Where(x => x.Id == m.CreatedById).Select(x => x.FullName).FirstOrDefault() ?? "",
                db.MemoryImages.Where(i => i.MemoryId == m.Id).OrderBy(i => i.Position).Select(i => i.ImageId).ToList(),
                db.MemoryVideos.Where(v => v.MemoryId == m.Id).OrderBy(v => v.Position).Select(v => v.VideoId).ToList(),
                m.CreatedAt,
                db.Reactions.Count(r => r.Target == ReactionTarget.Memory && r.TargetId == m.Id),
                db.Reactions.Any(r => r.Target == ReactionTarget.Memory && r.TargetId == m.Id && r.MemberId == viewerId),
                db.Comments.Count(c => c.Target == EngagementTarget.Memory && c.TargetId == m.Id),
                m.CreatedById == viewerId,
                m.CoverImageId))
            .ToListAsync(ct);
    }

    /// <summary>The shelf's years, with how many memories and photos each one holds. Two plain
    /// queries joined in memory, because a count nested inside a group is a shape that can fail
    /// to translate and leave the whole archive empty.</summary>
    public async Task<IReadOnlyList<YearCountRow>> ArchiveAsync(CancellationToken ct)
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
            .Select(x => new YearCountRow(x.Year, x.Count, photos.TryGetValue(x.Year, out var inYear) ? inYear : 0))
            .ToList();
    }

    public async Task<IReadOnlyList<int>> YearsAsync(CancellationToken ct) =>
        await db.Memories.Where(m => m.DeletedAt == null).Select(m => m.Year).Distinct().OrderByDescending(y => y).ToListAsync(ct);

    public async Task<IReadOnlyList<GuessGameRow>> GamesAsync(Guid viewerId, CancellationToken ct) =>
        await db.GuessGames.OrderByDescending(g => g.OpenedAt).Take(20)
            .Select(g => new GuessGameRow(g.Id, g.ImageId, g.Hint,
                db.Guesses.Count(x => x.GameId == g.Id), g.RevealedAt == null ? null : g.Answer,
                g.RevealedAt != null, g.CreatedById == viewerId))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<VoiceStoryRow>> StoriesAsync(CancellationToken ct) =>
        await db.VoiceStories.OrderByDescending(s => s.WeekKey)
            .Select(s => new VoiceStoryRow(s.Id, s.WeekKey, s.Title,
                db.Members.Where(m => m.Id == s.SpeakerId).Select(m => m.FullName).FirstOrDefault() ?? "",
                s.AudioId, s.DurationSeconds))
            .ToListAsync(ct);

    public Task<Memory?> FindMemoryAsync(Guid memoryId, CancellationToken ct) =>
        db.Memories.FirstOrDefaultAsync(m => m.Id == memoryId && m.DeletedAt == null, ct);

    public async Task AddMemoryAsync(Memory memory, CancellationToken ct) => await db.Memories.AddAsync(memory, ct);

    public async Task AddImagesAsync(IReadOnlyList<MemoryImage> images, CancellationToken ct) =>
        await db.MemoryImages.AddRangeAsync(images, ct);

    public async Task<IReadOnlyList<MemoryImage>> ImagesAsync(Guid memoryId, CancellationToken ct) =>
        await db.MemoryImages.Where(i => i.MemoryId == memoryId).OrderBy(i => i.Position).ToListAsync(ct);

    public void RemoveImages(IEnumerable<MemoryImage> images) => db.MemoryImages.RemoveRange(images);

    public async Task AddVideosAsync(IReadOnlyList<MemoryVideo> videos, CancellationToken ct) =>
        await db.MemoryVideos.AddRangeAsync(videos, ct);

    public async Task<IReadOnlyList<MemoryVideo>> VideosAsync(Guid memoryId, CancellationToken ct) =>
        await db.MemoryVideos.Where(v => v.MemoryId == memoryId).OrderBy(v => v.Position).ToListAsync(ct);

    public void RemoveVideos(IEnumerable<MemoryVideo> videos) => db.MemoryVideos.RemoveRange(videos);

    public Task<GuessGame?> FindGameAsync(Guid gameId, CancellationToken ct) =>
        db.GuessGames.FirstOrDefaultAsync(g => g.Id == gameId, ct);

    public async Task AddGameAsync(GuessGame game, CancellationToken ct) => await db.GuessGames.AddAsync(game, ct);

    public void UpdateGame(GuessGame game) => db.GuessGames.Update(game);

    public Task<bool> HasGuessedAsync(Guid gameId, Guid memberId, CancellationToken ct) =>
        db.Guesses.AnyAsync(g => g.GameId == gameId && g.MemberId == memberId, ct);

    public async Task AddGuessAsync(Guess guess, CancellationToken ct) => await db.Guesses.AddAsync(guess, ct);

    public Task<bool> AnyStoryInWeekAsync(string weekKey, CancellationToken ct) =>
        db.VoiceStories.AnyAsync(s => s.WeekKey == weekKey, ct);

    public async Task AddStoryAsync(VoiceStory story, CancellationToken ct) => await db.VoiceStories.AddAsync(story, ct);
}
