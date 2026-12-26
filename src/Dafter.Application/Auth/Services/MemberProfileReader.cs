using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain;
using Dafter.Domain.Auth;
using Dafter.Domain.Members;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Auth.Interfaces;

namespace Dafter.Application.Auth;

/// <summary>A hot read: every authorized request resolves the caller's profile, so it is cached.</summary>
public sealed class MemberProfileReader(IAppDbContext db, ICacheService cache) : IMemberProfileReader
{
    public Task<MemberProfile?> GetAsync(Guid memberId, CancellationToken ct) =>
        cache.GetOrCreateAsync(CacheKeys.MemberProfile(memberId), async token =>
        {
            var member = await db.Members.AsNoTracking().FirstOrDefaultAsync(m => m.Id == memberId, token);
            return member is null ? null : AuthRules.ToProfile(member);
        }, TimeSpan.FromMinutes(5), ct);
}
