using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Application.Kitchen.Interfaces;
using Dafter.Domain.Common;
using Dafter.Domain.Kitchen;

namespace Dafter.Application.Kitchen;

public sealed class KitchenReader(IUnitOfWork unitOfWork) : IKitchenReader
{
    public async Task<IReadOnlyList<DishDto>> ListAsync(Guid viewerId, string? weekKey, SectionFilter? filter, CancellationToken ct)
    {
        var search = filter is null || filter.IsEmpty
            ? KitchenFilter.None
            : new KitchenFilter(filter.MemberId, filter.Year, filter.Month, filter.Day);

        var rows = await unitOfWork.Kitchen.ListAsync(viewerId, weekKey, search, ct);
        return rows.Select(ToDto).ToList();
    }

    public async Task<DishDto?> WinnerAsync(string weekKey, CancellationToken ct)
    {
        var all = await ListAsync(Guid.Empty, weekKey, SectionFilter.None, ct);
        return all.OrderByDescending(d => d.Votes).FirstOrDefault();
    }

    private static DishDto ToDto(DishRow d) =>
        new(d.Id, d.Name, d.Note, d.OwnerId, d.OwnerName, d.ImageId,
            d.Votes, d.VotedByMe, d.CreatedAt, d.Likes, d.LikedByMe, d.Comments);
}
