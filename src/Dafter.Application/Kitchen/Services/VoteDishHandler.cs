using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Kitchen;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Kitchen.Interfaces;

namespace Dafter.Application.Kitchen;

public sealed class VoteDishHandler(IAppDbContext db, IClock clock) : IVoteDishHandler
{
    public async Task<Result<int>> HandleAsync(Guid memberId, Guid dishId, CancellationToken ct)
    {
        var dish = await db.Dishes.FirstOrDefaultAsync(d => d.Id == dishId && d.DeletedAt == null, ct);
        if (dish is null) return Result<int>.Fail("dish.not_found", "الطبق مش موجود.");

        var existing = await db.DishVotes.FirstOrDefaultAsync(v => v.DishId == dishId && v.MemberId == memberId, ct);
        if (existing is not null)
        {
            db.DishVotes.Remove(existing);
            await db.SaveChangesAsync(ct);
            return Result<int>.Ok(await db.DishVotes.CountAsync(v => v.DishId == dishId, ct));
        }

        db.DishVotes.Add(new DishVote { Id = Guid.NewGuid(), DishId = dishId, MemberId = memberId, CreatedAt = clock.UtcNow });
        await db.SaveChangesAsync(ct);
        return Result<int>.Ok(await db.DishVotes.CountAsync(v => v.DishId == dishId, ct));
    }
}
