using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Application.Kitchen.Interfaces;
using Dafter.Domain.Common;
using Dafter.Domain.Kitchen;

namespace Dafter.Application.Kitchen;

public sealed class VoteDishHandler(IUnitOfWork unitOfWork, IClock clock) : IVoteDishHandler
{
    public async Task<Result<int>> HandleAsync(Guid memberId, Guid dishId, CancellationToken ct)
    {
        var dish = await unitOfWork.Kitchen.FindDishAsync(dishId, ct);
        if (dish is null) return Result<int>.Fail("dish.not_found", "الطبق مش موجود.");

        var existing = await unitOfWork.Kitchen.FindVoteAsync(dishId, memberId, ct);
        if (existing is not null)
        {
            unitOfWork.Kitchen.RemoveVote(existing);
            await unitOfWork.SaveChangesAsync(ct);
            return Result<int>.Ok(await unitOfWork.Kitchen.CountVotesAsync(dishId, ct));
        }

        await unitOfWork.Kitchen.AddVoteAsync(new DishVote
        {
            Id = Guid.NewGuid(), DishId = dishId, MemberId = memberId, CreatedAt = clock.UtcNow
        }, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<int>.Ok(await unitOfWork.Kitchen.CountVotesAsync(dishId, ct));
    }
}
