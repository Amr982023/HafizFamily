using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Memories;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Memories.Interfaces;

namespace Dafter.Application.Memories;

public sealed class GuessGameHandler(IAppDbContext db, IClock clock) : IGuessGameHandler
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
