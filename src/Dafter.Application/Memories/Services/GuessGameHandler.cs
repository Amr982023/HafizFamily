using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Application.Memories.Interfaces;
using Dafter.Domain.Common;
using Dafter.Domain.Memories;

namespace Dafter.Application.Memories;

public sealed class GuessGameHandler(IUnitOfWork unitOfWork, IClock clock) : IGuessGameHandler
{
    public async Task<Result<Guid>> OpenAsync(Guid authorId, Guid imageId, string? hint, CancellationToken ct)
    {
        var game = new GuessGame(Guid.NewGuid(), imageId, hint, authorId, clock.UtcNow);
        await unitOfWork.Memories.AddGameAsync(game, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<Guid>.Ok(game.Id);
    }

    public async Task<Result<bool>> GuessAsync(Guid memberId, Guid gameId, string text, CancellationToken ct)
    {
        var game = await unitOfWork.Memories.FindGameAsync(gameId, ct);
        if (game is null) return Result<bool>.Fail("game.not_found", "اللعبة مش موجودة.");
        if (game.RevealedAt is not null) return Result<bool>.Fail("game.closed", "اللعبة اتكشفت خلاص.");
        if (await unitOfWork.Memories.HasGuessedAsync(gameId, memberId, ct))
            return Result<bool>.Fail("game.one_guess", "عندك تخمين واحد بس.");

        await unitOfWork.Memories.AddGuessAsync(new Guess
        {
            Id = Guid.NewGuid(), GameId = gameId, MemberId = memberId, Text = text.Trim(), CreatedAt = clock.UtcNow
        }, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<bool>.Ok(true);
    }

    public async Task<Result<string>> RevealAsync(Guid actorId, bool isAdmin, Guid gameId, string answer, CancellationToken ct)
    {
        var game = await unitOfWork.Memories.FindGameAsync(gameId, ct);
        if (game is null) return Result<string>.Fail("game.not_found", "اللعبة مش موجودة.");
        if (!isAdmin && game.CreatedById != actorId) return Result<string>.Fail("game.forbidden", "مش من حقك تكشف اللعبة دي.");

        game.Reveal(answer, clock.UtcNow);
        unitOfWork.Memories.UpdateGame(game);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<string>.Ok(answer);
    }
}
