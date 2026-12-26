namespace Dafter.Domain.Kitchen;

/// <summary>One dish as the kitchen lists it: the plate, who cooked it, and the counts beside it.</summary>
public sealed record DishRow(Guid Id, string Name, string? Note, Guid OwnerId, string OwnerName, Guid ImageId,
    int Votes, bool VotedByMe, DateTimeOffset CreatedAt, int Likes, bool LikedByMe, int Comments);

/// <summary>Where a search looks: a member, a year, a month or a day, all optional.</summary>
public sealed record KitchenFilter(Guid? MemberId, int? Year, int? Month, int? Day)
{
    public static readonly KitchenFilter None = new(null, null, null, null);

    public bool IsEmpty => MemberId is null && Year is null && Month is null && Day is null;
}

public interface IKitchenRepository
{
    Task<IReadOnlyList<DishRow>> ListAsync(Guid viewerId, string? weekKey, KitchenFilter filter, CancellationToken ct);

    Task<IReadOnlyList<string>> RecentWeekKeysAsync(int weeks, CancellationToken ct);

    Task<Dish?> FindDishAsync(Guid dishId, CancellationToken ct);

    Task AddDishAsync(Dish dish, CancellationToken ct);

    Task<DishVote?> FindVoteAsync(Guid dishId, Guid memberId, CancellationToken ct);

    Task AddVoteAsync(DishVote vote, CancellationToken ct);

    void RemoveVote(DishVote vote);

    Task<int> CountVotesAsync(Guid dishId, CancellationToken ct);
}
