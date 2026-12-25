using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Memories;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Memories;

public sealed record MemoryDto(Guid Id, int Year, int? Month, int? Day, string Title, string Body, string CreatedByName,
    IReadOnlyList<Guid> ImageIds, DateTimeOffset CreatedAt, int Likes, bool LikedByMe, int Comments, bool Mine,
    Guid? CoverImageId);

public sealed record GuessGameDto(Guid Id, Guid ImageId, string? Hint, int GuessCount, string? Answer, bool Revealed, bool Mine);

public sealed record VoiceStoryDto(Guid Id, string WeekKey, string Title, string SpeakerName, Guid AudioId, int DurationSeconds);

public sealed class MemoryReader(IAppDbContext db)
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

public sealed class CreateMemoryHandler(IAppDbContext db, IClock clock)
{
    public async Task<Result<Guid>> HandleAsync(Guid authorId, int year, int? month, int? day, string title, string body,
        IReadOnlyList<Guid>? imageIds, CancellationToken ct)
    {
        try
        {
            var memory = new Memory(Guid.NewGuid(), year, month, day, title, body, authorId, clock.UtcNow);
            db.Memories.Add(memory);
            var images = imageIds ?? [];
            for (var i = 0; i < Math.Min(images.Count, 20); i++)
                db.MemoryImages.Add(new MemoryImage { Id = Guid.NewGuid(), MemoryId = memory.Id, ImageId = images[i], Position = i });

            // Until someone picks another one, the cover is the first photo.
            memory.SetCover(images.Count > 0 ? images[0] : null);
            await db.SaveChangesAsync(ct);

            await Dafter.Application.Notifications.Notifier.FanOutAsync(db, clock,
                Dafter.Domain.Notifications.NotificationKind.MemoryNew, "memories",
                $"ذكرى جديدة: {memory.Title}", $"سنة {memory.Year}", memory.Id, authorId, ct);

            return Result<Guid>.Ok(memory.Id);
        }
        catch (Domain.DomainException ex)
        {
            return Result<Guid>.Fail(ex.Code, ex.Message);
        }
    }
}

/// <summary>
/// The person who wrote a memory, or the admin, can correct it later: the words, the year, and
/// the photos. Photos arrive as the whole set the screen shows, so removing one removes it.
/// A null photo list leaves the photos alone.
/// </summary>
public sealed class EditMemoryHandler(IAppDbContext db)
{
    public async Task<Result<bool>> HandleAsync(Guid actorId, bool isAdmin, Guid memoryId, int year, int? month, int? day,
        string title, string body, IReadOnlyList<Guid>? imageIds, Guid? coverImageId, CancellationToken ct)
    {
        var memory = await db.Memories.FirstOrDefaultAsync(m => m.Id == memoryId && m.DeletedAt == null, ct);
        if (memory is null) return Result<bool>.Fail("memory.not_found", "الذكرى مش موجودة.");
        if (!isAdmin && memory.CreatedById != actorId)
            return Result<bool>.Fail("memory.forbidden", "مش من حقك تعدّل الذكرى دي.");

        try
        {
            memory.Edit(year, month, day, title, body);
        }
        catch (Dafter.Domain.DomainException ex)
        {
            return Result<bool>.Fail(ex.Code, ex.Message);
        }

        var current = await db.MemoryImages.Where(i => i.MemoryId == memoryId)
            .OrderBy(i => i.Position).ToListAsync(ct);
        var photos = current.Select(row => row.ImageId).ToList();

        if (imageIds is not null)
        {
            photos = imageIds.Take(20).Distinct().ToList();
            db.MemoryImages.RemoveRange(current.Where(row => !photos.Contains(row.ImageId)));
            for (var position = 0; position < photos.Count; position++)
            {
                var row = current.FirstOrDefault(x => x.ImageId == photos[position]);
                if (row is null)
                    db.MemoryImages.Add(new MemoryImage
                    {
                        Id = Guid.NewGuid(), MemoryId = memoryId, ImageId = photos[position], Position = position
                    });
                else
                    row.Position = position;
            }
        }

        // The cover is one of the photos. If it was taken away, the first one left takes its place,
        // so the shelf never shows a memory with a blank cover while it still has photos.
        var cover = coverImageId ?? memory.CoverImageId;
        if (cover is null || !photos.Contains(cover.Value))
            cover = photos.Count > 0 ? photos[0] : null;
        memory.SetCover(cover);

        await db.SaveChangesAsync(ct);
        return Result<bool>.Ok(true);
    }
}

public sealed class GuessGameHandler(IAppDbContext db, IClock clock)
{
    public async Task<Result<Guid>> OpenAsync(Guid authorId, Guid imageId, string? hint, CancellationToken ct)
    {
        var game = new GuessGame(Guid.NewGuid(), imageId, hint, authorId, clock.UtcNow);
        db.GuessGames.Add(game);
        await db.SaveChangesAsync(ct);
        return Result<Guid>.Ok(game.Id);
    }

    public async Task<Result<bool>> GuessAsync(Guid memberId, Guid gameId, string text, CancellationToken ct)
    {
        var game = await db.GuessGames.FirstOrDefaultAsync(g => g.Id == gameId, ct);
        if (game is null) return Result<bool>.Fail("game.not_found", "اللعبة مش موجودة.");
        if (game.RevealedAt is not null) return Result<bool>.Fail("game.closed", "اللعبة اتكشفت خلاص.");
        if (await db.Guesses.AnyAsync(g => g.GameId == gameId && g.MemberId == memberId, ct))
            return Result<bool>.Fail("game.one_guess", "عندك تخمين واحد بس.");

        db.Guesses.Add(new Guess { Id = Guid.NewGuid(), GameId = gameId, MemberId = memberId, Text = text.Trim(), CreatedAt = clock.UtcNow });
        await db.SaveChangesAsync(ct);
        return Result<bool>.Ok(true);
    }

    public async Task<Result<string>> RevealAsync(Guid actorId, bool isAdmin, Guid gameId, string answer, CancellationToken ct)
    {
        var game = await db.GuessGames.FirstOrDefaultAsync(g => g.Id == gameId, ct);
        if (game is null) return Result<string>.Fail("game.not_found", "اللعبة مش موجودة.");
        if (!isAdmin && game.CreatedById != actorId) return Result<string>.Fail("game.forbidden", "مش من حقك تكشف اللعبة دي.");

        game.Reveal(answer, clock.UtcNow);
        await db.SaveChangesAsync(ct);
        return Result<string>.Ok(answer);
    }
}

public sealed class AddVoiceStoryHandler(IAppDbContext db, IClock clock)
{
    public async Task<Result<Guid>> HandleAsync(Guid speakerId, string weekKey, string title, Guid audioId, int durationSeconds, CancellationToken ct)
    {
        if (durationSeconds <= 0 || durationSeconds > 900) return Result<Guid>.Fail("story.bad_duration", "التسجيل لازم يكون أقل من ١٥ دقيقة.");
        if (await db.VoiceStories.AnyAsync(s => s.WeekKey == weekKey, ct))
            return Result<Guid>.Fail("story.exists", "في حكاية للأسبوع ده بالفعل.");

        var story = new VoiceStory(Guid.NewGuid(), weekKey, title, speakerId, audioId, durationSeconds, clock.UtcNow);
        db.VoiceStories.Add(story);
        await db.SaveChangesAsync(ct);
        return Result<Guid>.Ok(story.Id);
    }
}
