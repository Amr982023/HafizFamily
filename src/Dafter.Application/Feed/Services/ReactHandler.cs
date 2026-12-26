using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Application.Feed.Interfaces;
using Dafter.Domain.Common;
using Dafter.Domain.Feed;

namespace Dafter.Application.Feed;

public sealed class ReactHandler(IUnitOfWork unitOfWork, IClock clock) : IReactHandler
{
    public async Task<Result<bool>> HandleAsync(Guid memberId, ReactionTarget target, Guid targetId, string kind, CancellationToken ct)
    {
        var reactions = unitOfWork.Repository<Reaction>();
        var existing = await reactions.FindByAsync(r => r.Target == target && r.TargetId == targetId && r.MemberId == memberId, ct);
        if (existing is not null)
        {
            reactions.Remove(existing);
            await unitOfWork.SaveChangesAsync(ct);
            return Result<bool>.Ok(false);
        }

        await reactions.AddAsync(new Reaction { Id = Guid.NewGuid(), Target = target, TargetId = targetId, MemberId = memberId, Kind = kind, CreatedAt = clock.UtcNow }, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<bool>.Ok(true);
    }
}
