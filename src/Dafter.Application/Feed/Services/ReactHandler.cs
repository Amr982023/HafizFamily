using Dafter.Application.Common;
using Dafter.Domain.Feed;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Feed.Interfaces;

namespace Dafter.Application.Feed;

public sealed class ReactHandler(IAppDbContext db, Dafter.Application.Abstractions.IClock clock) : IReactHandler
{
    public async Task<Result<bool>> HandleAsync(Guid memberId, ReactionTarget target, Guid targetId, string kind, CancellationToken ct)
    {
        var existing = await db.Reactions.FirstOrDefaultAsync(r => r.Target == target && r.TargetId == targetId && r.MemberId == memberId, ct);
        if (existing is not null)
        {
            db.Reactions.Remove(existing);
            await db.SaveChangesAsync(ct);
            return Result<bool>.Ok(false);
        }

        db.Reactions.Add(new Reaction { Id = Guid.NewGuid(), Target = target, TargetId = targetId, MemberId = memberId, Kind = kind, CreatedAt = clock.UtcNow });
        await db.SaveChangesAsync(ct);
        return Result<bool>.Ok(true);
    }
}
