using Dafter.Application.Common;
using Dafter.Domain.Feed;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Feed.Interfaces;

public interface IFeedReader
{
    Task<IReadOnlyList<PostDto>> ListAsync(Guid viewerId, int take, DateTimeOffset? before,
        SectionFilter? filter, CancellationToken ct);
}
