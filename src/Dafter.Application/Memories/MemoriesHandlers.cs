using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Memories;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Memories;

public sealed record MemoryDto(Guid Id, int Year, string Title, string Body, string CreatedByName,
    IReadOnlyList<Guid> ImageIds, DateTimeOffset CreatedAt);

public sealed record GuessGameDto(Guid Id, Guid ImageId, string? Hint, int GuessCount, string? Answer, bool Revealed, bool Mine);

public sealed record VoiceStoryDto(Guid Id, string WeekKey, string Title, string SpeakerName, Guid AudioId, int DurationSeconds);

public sealed class MemoryReader(IAppDbContext db)
{
    public async Task<IReadOnlyList<MemoryDto>> ListAsync(int? year, CancellationToken ct)
    {
        var query = db.Memories.Where(m => m.DeletedAt == null);
        if (year is not null) query = query.Where(m => m.Year == year);

        return await query.OrderByDescending(m => m.Year).ThenByDescending(m => m.CreatedAt)
            .Select(m => new MemoryDto(m.Id, m.Year, m.Title, m.Body,
                db.Members.Where(x => x.Id == m.CreatedById).Select(x => x.FullName).FirstOrDefault() ?? "",
                db.MemoryImages.Where(i => i.MemoryId == m.Id).OrderBy(i => i.Position).Select(i => i.ImageId).ToList(),
                m.CreatedAt))
            .ToListAsync(ct);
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
    public async Task<Result<Guid>> HandleAsync(Guid authorId, int year, string title, string body, IReadOnlyList<Guid>? imageIds, CancellationToken ct)
    {
        try
        {
            var memory = new Memory(Guid.NewGuid(), year, title, body, authorId, clock.UtcNow);
            db.Memories.Add(memory);
            var images = imageIds ?? [];
            for (var i = 0; i < Math.Min(images.Count, 20); i++)
                db.MemoryImages.Add(new MemoryImage { Id = Guid.NewGuid(), MemoryId = memory.Id, ImageId = images[i], Position = i });
            await db.SaveChangesAsync(ct);
            return Result<Guid>.Ok(memory.Id);
        }
        catch (Domain.DomainException ex)
        {
            return Result<Guid>.Fail(ex.Code, ex.Message);
        }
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
