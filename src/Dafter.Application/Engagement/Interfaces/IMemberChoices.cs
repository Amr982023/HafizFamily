using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Feed;

namespace Dafter.Application.Engagement.Interfaces;

public interface IMemberChoices
{
    Task<IReadOnlyList<MemberChoice>> ActiveAsync(CancellationToken ct);
}
