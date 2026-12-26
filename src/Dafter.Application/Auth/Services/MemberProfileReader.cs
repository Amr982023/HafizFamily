using Dafter.Application.Abstractions;
using Dafter.Application.Auth.Interfaces;
using Dafter.Application.Common;
using Dafter.Domain.Common;

namespace Dafter.Application.Auth;

/// <summary>A hot read: every authorized request resolves the caller's profile, so it is cached.</summary>
public sealed class MemberProfileReader(IUnitOfWork unitOfWork, ICacheService cache) : IMemberProfileReader
{
    public Task<MemberProfile?> GetAsync(Guid memberId, CancellationToken ct) =>
        cache.GetOrCreateAsync(CacheKeys.MemberProfile(memberId), async token =>
        {
            var member = await unitOfWork.Auth.ReadProfileAsync(memberId, token);
            return member is null ? null : AuthRules.ToProfile(member);
        }, TimeSpan.FromMinutes(5), ct);
}
